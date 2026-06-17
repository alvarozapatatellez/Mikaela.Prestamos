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
            try
            {
                var token = Request.Cookies["access_token"];
                var request = new HttpRequestMessage(HttpMethod.Get, "api/navigation");
                if (!string.IsNullOrEmpty(token))
                    request.Headers.Authorization = new("Bearer", token);

                var response = await _prestamosApi.SendAsync(request);
                var content = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);

                if (content.TryGetProperty("data", out var data))
                {
                    var modules = JsonSerializer.Deserialize<List<NavigationModuleDto>>(data.GetRawText(), _jsonOptions);
                    return Ok(new { success = true, data = modules });
                }

                return StatusCode(503, new { success = false, error = "No se pudo obtener navegación" });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new { success = false, error = "Servicio no disponible" });
            }
        }
    }
}
