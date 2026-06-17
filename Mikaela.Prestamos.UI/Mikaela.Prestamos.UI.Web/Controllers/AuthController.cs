using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Merakodesoft.Auth.Contracts.DTOs;
using Merakodesoft.Auth.Contracts.Responses;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.UI.Shared.Models;

namespace Mikaela.Prestamos.UI.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly HttpClient _prestamosApi;
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        public AuthController(IHttpClientFactory httpClientFactory)
        {
            _prestamosApi = httpClientFactory.CreateClient("PrestamosApi");
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                var response = await _prestamosApi.PostAsJsonAsync("api/auth/login", request);
                var content = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
                var success = content.GetProperty("success").GetBoolean();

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

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = data.GetProperty("expiresAt").GetDateTime(),
                };

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity), authProperties);

                Response.Cookies.Append("access_token", accessToken, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Expires = data.GetProperty("expiresAt").GetDateTime()
                });

                var userInfo = new UserInfo
                {
                    UserId = user.GetProperty("userId").GetGuid(),
                    TenantId = user.GetProperty("tenantId").GetGuid(),
                    Email = user.GetProperty("email").GetString()!,
                    FullName = user.TryGetProperty("fullName", out var fn) && fn.ValueKind == JsonValueKind.String ? fn.GetString() : null,
                    TenantName = user.TryGetProperty("tenantName", out var tn) && tn.ValueKind == JsonValueKind.String ? tn.GetString() : null,
                };

                return Ok(new LoginResult { Success = true, User = userInfo });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new LoginResult { Success = false, Error = "Servicio no disponible" });
            }
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            Response.Cookies.Delete("access_token");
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
            };

            return Ok(new { success = true, data = userInfo });
        }
    }
}
