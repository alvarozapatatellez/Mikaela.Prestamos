using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mikaela.Prestamos.UI.Web.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/proxy")]
    public class ProxyController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        public ProxyController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet("{**path}")]
        public Task<IActionResult> Get(string path) => Forward(HttpMethod.Get, path);

        [HttpPost("{**path}")]
        public Task<IActionResult> Post(string path) => Forward(HttpMethod.Post, path);

        [HttpPut("{**path}")]
        public Task<IActionResult> Put(string path) => Forward(HttpMethod.Put, path);

        [HttpDelete("{**path}")]
        public Task<IActionResult> Delete(string path) => Forward(HttpMethod.Delete, path);

        [HttpPatch("{**path}")]
        public Task<IActionResult> Patch(string path) => Forward(HttpMethod.Patch, path);

        private async Task<IActionResult> Forward(HttpMethod method, string path)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("PrestamosApi");
                var accessToken = Request.Cookies["access_token"];
                if (!string.IsNullOrEmpty(accessToken))
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                var queryString = Request.QueryString.Value ?? "";
                var requestUri = $"api/{path}{queryString}";
                var request = new HttpRequestMessage(method, requestUri);

                if (method != HttpMethod.Get && method != HttpMethod.Delete)
                {
                    using var reader = new StreamReader(Request.Body, Encoding.UTF8);
                    var body = await reader.ReadToEndAsync();
                    request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                }

                var response = await client.SendAsync(request);
                var responseBody = await response.Content.ReadAsStringAsync();
                return Content(responseBody, response.Content.Headers.ContentType?.ToString() ?? "application/json");
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new { success = false, error = "Servicio no disponible" });
            }
        }
    }
}