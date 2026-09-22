using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class ApiService : IApiService
    {
        private readonly HttpClient _http;
        private readonly ISesionExpiradaNotifier? _notifier;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public ApiService(HttpClient http, ISesionExpiradaNotifier? notifier = null)
        {
            _http = http;
            _notifier = notifier;
        }

        private async Task Notificar401Async(HttpStatusCode statusCode)
        {
            if (statusCode != HttpStatusCode.Unauthorized || _notifier is null)
                return;
            await _notifier.NotificarAsync();
        }

        public async Task<T?> GetAsync<T>(string endpoint)
        {
            var response = await _http.GetAsync($"api/proxy/{endpoint}");
            var content = await response.Content.ReadAsStringAsync();

            if ((int)response.StatusCode >= 500)
            {
                var error = ExtractError(content) ?? MensajeSegunEstado(response.StatusCode);
                throw new InvalidOperationException(error);
            }

            if (!response.IsSuccessStatusCode)
            {
                await Notificar401Async(response.StatusCode);
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                    throw new InvalidOperationException(MensajeSegunEstado(response.StatusCode));
                return default;
            }

            var wrapper = JsonSerializer.Deserialize<ApiResponse<T>>(content, _json);
            if (wrapper is not null && !wrapper.Success && !string.IsNullOrEmpty(wrapper.Error))
                throw new InvalidOperationException(wrapper.Error);
            return wrapper is not null ? wrapper.Data : default;
        }

        public async Task<List<T>> GetListAsync<T>(string endpoint)
        {
            var response = await _http.GetAsync($"api/proxy/{endpoint}");
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                var error = ExtractError(errorContent) ?? MensajeSegunEstado(response.StatusCode);
                await Notificar401Async(response.StatusCode);
                throw new InvalidOperationException(error);
            }
            var content = await response.Content.ReadAsStringAsync();

            // Try the expected ApiResponse<List<T>> wrapper first.
            try
            {
                var wrapper = JsonSerializer.Deserialize<ApiResponse<List<T>>>(content, _json);
                if (wrapper is not null && (wrapper.Data is not null || wrapper.Success))
                {
                    return wrapper.Data ?? [];
                }
            }
            catch (JsonException)
            {
                // Not a wrapped response; fall through to raw-array handling.
            }

            // Fallback: the API may have returned a raw array (e.g. stale build).
            var rawList = JsonSerializer.Deserialize<List<T>>(content, _json);
            return rawList ?? [];
        }

        public async Task<T?> PostAsync<T>(string endpoint, object data)
        {
            var response = await _http.PostAsJsonAsync($"api/proxy/{endpoint}", data);
            return await HandleWriteAsync<T>(response);
        }

        public async Task<T?> PutAsync<T>(string endpoint, object data)
        {
            var response = await _http.PutAsJsonAsync($"api/proxy/{endpoint}", data);
            return await HandleWriteAsync<T>(response);
        }

        public async Task<bool> DeleteAsync(string endpoint)
        {
            var response = await _http.DeleteAsync($"api/proxy/{endpoint}");
            if (!response.IsSuccessStatusCode)
                await Notificar401Async(response.StatusCode);
            return response.IsSuccessStatusCode;
        }

        public async Task<T?> UploadFileAsync<T>(string endpoint, byte[] archivo, string fileName, string fieldName = "archivo")
        {
            // Blazor WebAssembly no serializa el multipart en fetch con boundary consistente, así que
            // el cliente envía los bytes crudos del .xlsx y el proxy (BFF) construye el multipart real.
            var content = new ByteArrayContent(archivo);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            content.Headers.TryAddWithoutValidation("X-Archivo-Nombre", fileName);

            var response = await _http.PostAsync($"api/proxy/{endpoint}", content);
            return await HandleWriteAsync<T>(response);
        }

        public async Task<byte[]?> GetBytesAsync(string endpoint)
        {
            try
            {
                var response = await _http.GetAsync($"api/proxy/{endpoint}");
                if (!response.IsSuccessStatusCode)
                {
                    await Notificar401Async(response.StatusCode);
                    return null;
                }
                return await response.Content.ReadAsByteArrayAsync();
            }
            catch
            {
                return null;
            }
        }

        private async Task<T?> HandleWriteAsync<T>(HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                var error = ExtractError(content) ?? MensajeSegunEstado(response.StatusCode);
                var data = TryExtractData<T>(content);
                await Notificar401Async(response.StatusCode);
                throw new ApiStatusException<T>(response.StatusCode, error, data);
            }

            var wrapper = JsonSerializer.Deserialize<ApiResponse<T>>(content, _json);
            if (wrapper is not null && !wrapper.Success && !string.IsNullOrEmpty(wrapper.Error))
                throw new ApiStatusException<T>(response.StatusCode, wrapper.Error, wrapper.Data);
            return wrapper is not null ? NormalizarRespuesta(wrapper) : default;
        }

        private static T? NormalizarRespuesta<T>(ApiResponse<T> wrapper)
        {
            // Los endpoints de acciones (iniciar/completar/eliminar, etc.) responden Ok(ApiResponse.Ok("..."))
            // sin campo data. Para Task<bool> eso se deserializa como false y el cliente reporta fallo aunque
            // la operación sí se realizó en el servidor. Si success=true y no vino data, asumimos true.
            if (typeof(T) == typeof(bool) && wrapper.Success && EqualityComparer<T>.Default.Equals(wrapper.Data, default!))
                return (T)(object)true;
            return wrapper.Data;
        }

        private static T? TryExtractData<T>(string content)
        {
            try
            {
                using var doc = JsonDocument.Parse(content);
                if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind != JsonValueKind.Null)
                    return JsonSerializer.Deserialize<T>(data.GetRawText(), _json);
            }
            catch (JsonException)
            {
            }
            return default;
        }

        private static string MensajeSegunEstado(HttpStatusCode status) => status switch
        {
            HttpStatusCode.Unauthorized => "Tu sesión ha expirado. Inicia sesión nuevamente.",
            HttpStatusCode.Forbidden => "No tienes permiso para realizar esta acción.",
            _ => $"Error HTTP {(int)status}"
        };

        private static string? ExtractError(string content)
        {
            try
            {
                using var doc = JsonDocument.Parse(content);
                if (doc.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
                    return error.GetString();
            }
            catch (JsonException)
            {
            }
            return null;
        }

        private class ApiResponse<T>
        {
            public bool Success { get; set; }
            public T? Data { get; set; }
            public string? Error { get; set; }
        }
    }
}