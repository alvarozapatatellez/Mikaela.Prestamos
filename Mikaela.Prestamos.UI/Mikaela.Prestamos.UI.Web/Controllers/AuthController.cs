using Merakodesoft.Auth.Contracts.DTOs;
using Merakodesoft.Auth.Contracts.Responses;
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
                // Forzar producto préstamos para que el JWT tenga audience correcto y product_access
                request.ProductCode = "prestamos";
                var response = await _authApi.PostAsJsonAsync("api/Authentication/login", request);

                if (!response.IsSuccessStatusCode)
                {
                    var errorRaw = await response.Content.ReadAsStringAsync();
                    var errorMessage = ExtractErrorMessage(errorRaw) ?? "Credenciales inválidas o usuario no encontrado";
                    return StatusCode((int)response.StatusCode, new LoginResult
                    {
                        Success = false,
                        Error = errorMessage
                    });
                }

                var wrapper = await response.Content.ReadFromJsonAsync<ApiSuccessResponse<LoginResponse>>(_jsonOptions);
                if (wrapper?.Data is null)
                {
                    return Unauthorized(new LoginResult
                    {
                        Success = false,
                        Error = "Respuesta inválida de Auth Central"
                    });
                }

                var data = wrapper.Data;
                var accessToken = data.AccessToken;
                var user = data.User;

                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new(ClaimTypes.Email, user.Email),
                    new("tenantId", user.TenantId.ToString()),
                };

                if (!string.IsNullOrEmpty(user.TenantName))
                    claims.Add(new Claim("tenantName", user.TenantName));

                if (!string.IsNullOrEmpty(user.FullName))
                    claims.Add(new Claim(ClaimTypes.Name, user.FullName));

                var jwtPermissions = ExtractJwtClaims(accessToken, "permission");
                foreach (var perm in jwtPermissions)
                    claims.Add(new Claim("permission", perm));

                var jwtRoles = ExtractJwtClaims(accessToken, ClaimTypes.Role);
                foreach (var role in jwtRoles)
                    claims.Add(new Claim(ClaimTypes.Role, role));

                DateTimeOffset expiresUtc = data.ExpiresAt.ToUniversalTime();
                var refreshToken = data.RefreshToken;

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
                    new AuthenticationProperties
                    {
                        IsPersistent = true,
                        ExpiresUtc = expiresUtc,
                        AllowRefresh = true
                    });

                var userId = user.UserId.ToString();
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
                    UserId = user.UserId,
                    TenantId = user.TenantId,
                    Email = user.Email,
                    FullName = user.FullName,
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

        private static string? ExtractErrorMessage(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
                    return error.GetString();
                if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                    return message.GetString();
                if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                    return title.GetString();
            }
            catch { }
            return null;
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