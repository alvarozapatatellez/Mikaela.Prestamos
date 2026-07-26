using System.Security.Claims;
using Merakodesoft.Auth.ApiClient;
using Merakodesoft.Auth.Contracts.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;

namespace Mikaela.Prestamos.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthApiClient _authApiClient;

        public AuthController(IAuthApiClient authApiClient)
        {
            _authApiClient = authApiClient;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
        {
            try
            {
                request.ProductCode = "prestamos";
                var result = await _authApiClient.Auth.LoginAsync(request, cancellationToken);
                return Ok(ApiResponse<LoginResponse>.Ok(result.Data));
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(503, ApiResponse.Failure("Servicio de autenticación no disponible", ex.Message));
            }
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _authApiClient.Auth.RefreshTokenAsync(request, cancellationToken);
                return Ok(ApiResponse<RefreshTokenResponse>.Ok(result.Data));
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(503, ApiResponse.Failure("Servicio de autenticación no disponible", ex.Message));
            }
        }

        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var tenantIdClaim = User.FindFirst("tenant_id")?.Value;
            var emailClaim = User.FindFirst(ClaimTypes.Email)?.Value;

            if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
                return Unauthorized(ApiResponse.Failure("Usuario no autenticado"));

            var tenantId = tenantIdClaim is not null && Guid.TryParse(tenantIdClaim, out var tid) ? tid : Guid.Empty;

            var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
            var permissions = User.FindAll("permission").Select(c => c.Value).ToList();

            var userInfo = new
            {
                UserId = userId,
                TenantId = tenantId,
                Email = emailClaim ?? "",
                Roles = roles,
                Permissions = permissions
            };

            return Ok(ApiResponse<object>.Ok(userInfo));
        }
    }
}
