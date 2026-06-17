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
    }
}
