using System.Net.Http.Json;
using System.Text.Json;
using Merakodesoft.Auth.Contracts.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mikaela.Prestamos.UI.Web.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class NavigationController : ControllerBase
    {
        private readonly HttpClient _prestamosApi;
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        public NavigationController(IHttpClientFactory httpClientFactory)
        {
            _prestamosApi = httpClientFactory.CreateClient("PrestamosApi");
        }

        [HttpGet]
        public async Task<IActionResult> GetNavigation()
        {
            return await ProxyGetAsync("api/navigation");
        }

        [HttpGet("for-assignment")]
        public async Task<IActionResult> GetNavigationForAssignment([FromQuery] Guid? tenantId)
        {
            var query = $"api/navigation/for-assignment";
            if (tenantId.HasValue)
                query += $"?tenantId={tenantId}";
            return await ProxyGetAsync(query);
        }

        private async Task<IActionResult> ProxyGetAsync(string path)
        {
            try
            {
                var token = Request.Cookies["access_token"];
                var request = new HttpRequestMessage(HttpMethod.Get, path);
                if (!string.IsNullOrEmpty(token))
                    request.Headers.Authorization = new("Bearer", token);

                var response = await _prestamosApi.SendAsync(request);
                var content = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);

                if (content.TryGetProperty("data", out var data))
                    return Ok(new { success = true, data });

                return StatusCode(503, new { success = false, error = "No se pudo obtener navegación" });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new { success = false, error = "Servicio no disponible" });
            }
        }
    }
}
