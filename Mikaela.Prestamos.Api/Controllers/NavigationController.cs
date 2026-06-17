using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class NavigationController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public NavigationController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> GetNavigation(CancellationToken cancellationToken)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("AuthApi");
                var response = await client.GetAsync("api/Menus/navigation?productCode=prestamos", cancellationToken);
                response.EnsureSuccessStatusCode();
                var envelope = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
                var data = envelope.TryGetProperty("data", out var d) ? d : envelope;
                return Ok(ApiResponse<object>.Ok(data));
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(503, ApiResponse.Failure(
                    "No se pudo conectar con el servidor de autenticación", ex.Message));
            }
        }
    }
}
