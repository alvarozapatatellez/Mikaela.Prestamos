using Merakodesoft.Auth.Contracts.DTOs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.UI.Shared.Models;
using Mikaela.Prestamos.UI.Web.Services;
using System.Security.Claims;
using System.Text.Json;

namespace Mikaela.Prestamos.UI.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly HttpClient _authApi;
        private readonly ServerAccessTokenStore _accessTokenStore;
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        public AuthController(IHttpClientFactory httpClientFactory, ServerAccessTokenStore accessTokenStore)
        {
            // Apunta al cliente "AuthApi" (Auth Central)
            _authApi = httpClientFactory.CreateClient("AuthApi");
            _accessTokenStore = accessTokenStore;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                var response = await _authApi.PostAsJsonAsync("api/auth/login", request);

                if (!response.IsSuccessStatusCode)
                {
                    var errorRaw = await response.Content.ReadAsStringAsync();
                    return StatusCode((int)response.StatusCode, new LoginResult
                    {
                        Success = false,
                        Error = $"Error en Auth Central: {errorRaw}"
                    });
                }

                var content = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
                var success = content.TryGetProperty("success", out var succProp) && succProp.GetBoolean();

                if (!success)
                {
                    var error = content.TryGetProperty("error", out var err) ? err.GetString() : "Credenciales inválidas";
                    return Unauthorized(new LoginResult { Success = false, Error = error });
                }

                var data = content.GetProperty("data");
                var accessToken = data.GetProperty("accessToken").GetString()!;
                var user = data.GetProperty("user");

                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, user.GetProperty("userId").GetGuid().ToString()),
                    new(ClaimTypes.Email, user.GetProperty("email").GetString()!),
                    new("tenantId", user.GetProperty("tenantId").GetGuid().ToString()),
                };

                if (user.TryGetProperty("fullName", out var fullName) && fullName.ValueKind == JsonValueKind.String)
                    claims.Add(new Claim(ClaimTypes.Name, fullName.GetString()!));
                if (user.TryGetProperty("tenantName", out var tenantName) && tenantName.ValueKind == JsonValueKind.String)
                    claims.Add(new Claim("tenantName", tenantName.GetString()!));

                var jwtPermissions = ExtractJwtClaims(accessToken, "permission");
                foreach (var perm in jwtPermissions)
                    claims.Add(new Claim("permission", perm));

                var jwtRoles = ExtractJwtClaims(accessToken, ClaimTypes.Role);
                foreach (var role in jwtRoles)
                    claims.Add(new Claim(ClaimTypes.Role, role));

                DateTimeOffset expiresUtc = DateTimeOffset.UtcNow.AddHours(8);
                if (data.TryGetProperty("expiresAt", out var expiresProp))
                {
                    if (expiresProp.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(expiresProp.GetString(), out var parsedDate))
                    {
                        expiresUtc = parsedDate.ToUniversalTime();
                    }
                }

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = expiresUtc,
                    AllowRefresh = true
                };

                var refreshToken = data.GetProperty("refreshToken").GetString()!;

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                var userId = user.GetProperty("userId").GetGuid().ToString();
                _accessTokenStore.Set(userId, accessToken, expiresUtc.UtcDateTime);

                var isHttps = Request.IsHttps || Request.Headers["X-Forwarded-Proto"] == "https";

                Response.Cookies.Append("refresh_token", refreshToken, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = isHttps,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(7)
                });

                var userInfo = new UserInfo
                {
                    UserId = user.GetProperty("userId").GetGuid(),
                    TenantId = user.GetProperty("tenantId").GetGuid(),
                    Email = user.GetProperty("email").GetString()!,
                    FullName = user.TryGetProperty("fullName", out var fn) && fn.ValueKind == JsonValueKind.String ? fn.GetString() : null,
                    TenantName = user.TryGetProperty("tenantName", out var tn) && tn.ValueKind == JsonValueKind.String ? tn.GetString() : null,
                    Roles = jwtRoles,
                    Permissions = jwtPermissions,
                };

                return Ok(new LoginResult { Success = true, User = userInfo });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new LoginResult { Success = false, Error = "Servicio de Autenticación no disponible" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new LoginResult { Success = false, Error = $"Error en BFF: {ex.Message}" });
            }
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId))
                _accessTokenStore.Remove(userId);

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            Response.Cookies.Delete("access_token");
            Response.Cookies.Delete("refresh_token");
            return Ok();
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            var user = HttpContext.User;
            if (user?.Identity?.IsAuthenticated != true)
                return Unauthorized();

            var userInfo = new UserInfo
            {
                UserId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!),
                TenantId = Guid.Parse(user.FindFirstValue("tenantId")!),
                Email = user.FindFirstValue(ClaimTypes.Email)!,
                FullName = user.FindFirstValue(ClaimTypes.Name),
                TenantName = user.FindFirstValue("tenantName"),
                Roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList(),
                Permissions = user.FindAll("permission").Select(c => c.Value).ToList(),
            };

            return Ok(new { success = true, data = userInfo });
        }

        private static List<string> ExtractJwtClaims(string jwt, string claimType)
        {
            var parts = jwt.Split('.');
            if (parts.Length < 2) return new();

            var payload = parts[1];
            var padded = (payload.Length % 4) switch
            {
                2 => payload + "==",
                3 => payload + "=",
                _ => payload
            };
            padded = padded.Replace('-', '+').Replace('_', '/');

            var jsonBytes = Convert.FromBase64String(padded);
            var json = JsonSerializer.Deserialize<JsonElement>(jsonBytes);

            if (json.TryGetProperty(claimType, out var element))
            {
                if (element.ValueKind == JsonValueKind.Array)
                    return element.EnumerateArray().Select(e => e.GetString()!).Where(s => s is not null).ToList()!;
                if (element.ValueKind == JsonValueKind.String)
                    return new List<string> { element.GetString()! };
            }
            return new();
        }
    }
}