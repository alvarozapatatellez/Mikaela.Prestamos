using System.IO;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Merakodesoft.Auth.Contracts.DTOs;
using Merakodesoft.Auth.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.UI.Web.Services;

namespace Mikaela.Prestamos.UI.Web.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/proxy")]
    public class ProxyController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ServerAccessTokenStore _accessTokenStore;
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        public ProxyController(IHttpClientFactory httpClientFactory, ServerAccessTokenStore accessTokenStore)
        {
            _httpClientFactory = httpClientFactory;
            _accessTokenStore = accessTokenStore;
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
                var request = await BuildRequestAsync(method, path);
                var response = await SendWithRefreshAsync(request);
                var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";

                // Binarios (imágenes/archivos desde /api/archivos) se reenvían como bytes;
                // leerlos con ReadAsStringAsync los corrompería.
                if (!EsContenidoTexto(contentType))
                {
                    var bytes = await response.Content.ReadAsByteArrayAsync();
                    Response.StatusCode = (int)response.StatusCode;
                    return File(bytes, contentType);
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                var result = Content(responseBody, contentType);
                result.StatusCode = (int)response.StatusCode;
                return result;
            }
catch (HttpRequestException)
            {
                return StatusCode(503, new { success = false, error = "Servicio no disponible" });
            }
            catch (Exception ex)
            {
                var environment = (Environment.GetEnvironmentVariable("ENVIRONMENT") ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"))?.ToLowerInvariant();
                var mensaje = string.Equals(environment, "production", StringComparison.OrdinalIgnoreCase)
                    ? "Error interno en el proxy"
                    : $"Error interno en el proxy: {ex.Message} {ex.InnerException?.Message}".Trim();
                return StatusCode(500, new { success = false, error = mensaje, traceId = HttpContext.TraceIdentifier });
            }
        }

        private static bool EsContenidoTexto(string contentType)
        {
            var media = contentType.Split(';')[0].Trim().ToLowerInvariant();
            return media.StartsWith("application/json")
                || media.Contains("json")
                || media.StartsWith("text/")
                || media.StartsWith("application/xml")
                || media.StartsWith("application/x-www-form-urlencoded");
        }

        private async Task<HttpRequestMessage> BuildRequestAsync(HttpMethod method, string path)
        {
            var queryString = Request.QueryString.Value ?? "";
            var requestUri = $"api/{path}{queryString}";
            var request = new HttpRequestMessage(method, requestUri);

            if (method != HttpMethod.Get && method != HttpMethod.Delete)
            {
                var contentType = Request.ContentType;
                if (contentType != null && contentType.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
                {
                    // Un multipart real (cliente MAUI/desktop) se reenvía tal cual; el header se
                    // copia sin validar porque MediaTypeHeaderValue no soporta boundary con comillas.
                    using var ms = new MemoryStream();
                    await Request.Body.CopyToAsync(ms);
                    var byteContent = new ByteArrayContent(ms.ToArray());
                    byteContent.Headers.TryAddWithoutValidation("Content-Type", contentType);
                    request.Content = byteContent;
                }
                else if (contentType != null && contentType.StartsWith("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", StringComparison.OrdinalIgnoreCase))
                {
                    // Blazor WebAssembly no serializa en el fetch un multipart con boundary consistente
                    // con su cuerpo, por lo que al API la parte 'archivo' le llega vacía. El cliente web
                    // envía los bytes crudos del .xlsx y aquí se construye el multipart canónico cuyo
                    // IFormFile el API siempre enlaza.
                    using var ms = new MemoryStream();
                    await Request.Body.CopyToAsync(ms);
                    var body = ms.ToArray();
                    var upload = new MultipartFormDataContent();
                    var fileName = Request.Headers["X-Archivo-Nombre"].ToString();
                    upload.Add(new ByteArrayContent(body), "archivo", string.IsNullOrEmpty(fileName) ? "cartera.xlsx" : fileName);
                    request.Content = upload;
                }
                else
                {
                    using var reader = new StreamReader(Request.Body, Encoding.UTF8);
                    var body = await reader.ReadToEndAsync();
                    request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                }
            }

            return request;
        }

        private async Task<HttpResponseMessage> SendWithRefreshAsync(HttpRequestMessage request)
        {
            var client = _httpClientFactory.CreateClient("PrestamosApi");
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var accessToken = string.IsNullOrEmpty(userId) ? null : _accessTokenStore.Get(userId);
            if (!string.IsNullOrEmpty(accessToken))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await client.SendAsync(request);

            if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                return response;

            // Try refresh
            var refreshed = await TryRefreshAsync();
            if (!refreshed)
            {
                if (!string.IsNullOrEmpty(userId))
                    _accessTokenStore.Remove(userId);
                Response.Cookies.Delete("access_token");
                Response.Cookies.Delete("refresh_token");
                return response;
            }

            // Retry original request with new token
            var retryRequest = await CloneRequestAsync(request);
            var newAccessToken = string.IsNullOrEmpty(userId) ? null : _accessTokenStore.Get(userId);
            client.DefaultRequestHeaders.Authorization = null;
            if (!string.IsNullOrEmpty(newAccessToken))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newAccessToken);

            return await client.SendAsync(retryRequest);
        }

        private async Task<bool> TryRefreshAsync()
        {
            var refreshToken = Request.Cookies["refresh_token"];
            if (string.IsNullOrEmpty(refreshToken))
                return false;

            try
            {
                // Cambiar "PrestamosApi" por "AuthApi"
                var client = _httpClientFactory.CreateClient("AuthApi");
                var refreshResponse = await client.PostAsJsonAsync("api/Authentication/refresh", new RefreshTokenRequest { RefreshToken = refreshToken });
                if (!refreshResponse.IsSuccessStatusCode)
                    return false;

                var wrapper = await refreshResponse.Content.ReadFromJsonAsync<ApiSuccessResponse<RefreshTokenResponse>>(_jsonOptions);
                if (wrapper?.Data is null)
                    return false;

                var data = wrapper.Data;
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(userId))
                    _accessTokenStore.Set(userId, data.AccessToken, data.ExpiresAt);

                Response.Cookies.Append("refresh_token", data.RefreshToken, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(7)
                });

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static async Task<HttpRequestMessage> CloneRequestAsync(HttpRequestMessage request)
        {
            var clone = new HttpRequestMessage(request.Method, request.RequestUri);

            foreach (var header in request.Headers)
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

            if (request.Content != null)
            {
                if (request.Content is ByteArrayContent byteArray)
                {
                    var bytes = await byteArray.ReadAsByteArrayAsync();
                    var cloneBytes = new ByteArrayContent(bytes);
                    cloneBytes.Headers.ContentType = request.Content.Headers.ContentType;
                    foreach (var header in request.Content.Headers)
                        cloneBytes.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    clone.Content = cloneBytes;
                }
                else
                {
                    var content = request.Content.ReadAsStringAsync().Result;
                    clone.Content = new StringContent(content, Encoding.UTF8, request.Content.Headers.ContentType?.MediaType ?? "application/json");
                    foreach (var header in request.Content.Headers)
                        clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }

            return clone;
        }
    }
}
