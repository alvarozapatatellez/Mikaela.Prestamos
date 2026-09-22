using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    public class MauiApiService : IApiService
    {
        private readonly HttpClient _http;
        private readonly ISesionExpiradaNotifier? _notifier;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public MauiApiService(HttpClient http, ISesionExpiradaNotifier? notifier = null)
        {
            _http = http;
            _notifier = notifier;
        }

        public async Task<T?> GetAsync<T>(string endpoint)
        {
            var response = await _http.GetAsync($"api/{endpoint}");
            var content = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw await BuildStatusException<T>(response.StatusCode, content);
            var wrapper = JsonSerializer.Deserialize<ApiResponse<T>>(content, _json);
            return wrapper is not null ? wrapper.Data : default;
        }

        public async Task<List<T>> GetListAsync<T>(string endpoint)
        {
            var response = await _http.GetAsync($"api/{endpoint}");
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw await BuildStatusException<List<T>>(response.StatusCode, errorContent);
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
            var response = await _http.PostAsJsonAsync($"api/{endpoint}", data);
            var content = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw await BuildStatusException<T>(response.StatusCode, content);
            var wrapper = JsonSerializer.Deserialize<ApiResponse<T>>(content, _json);
            return wrapper is not null ? NormalizarRespuesta(wrapper) : default;
        }

        public async Task<T?> PutAsync<T>(string endpoint, object data)
        {
            var response = await _http.PutAsJsonAsync($"api/{endpoint}", data);
            var content = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw await BuildStatusException<T>(response.StatusCode, content);
            var wrapper = JsonSerializer.Deserialize<ApiResponse<T>>(content, _json);
            return wrapper is not null ? NormalizarRespuesta(wrapper) : default;
        }

        public async Task<bool> DeleteAsync(string endpoint)
        {
            var response = await _http.DeleteAsync($"api/{endpoint}");
            if (!response.IsSuccessStatusCode)
                await Notificar401Async(response.StatusCode);
            return response.IsSuccessStatusCode;
        }

        public async Task<T?> UploadFileAsync<T>(string endpoint, byte[] archivo, string fileName, string fieldName = "archivo")
        {
            using var content = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(archivo);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            content.Add(fileContent, fieldName, fileName);

            var response = await _http.PostAsync($"api/{endpoint}", content);
            var responseContent = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw await BuildStatusException<T>(response.StatusCode, responseContent);
            var wrapper = JsonSerializer.Deserialize<ApiResponse<T>>(responseContent, _json);
            if (wrapper is not null && !wrapper.Success && !string.IsNullOrEmpty(wrapper.Error))
                throw new ApiStatusException<T>(response.StatusCode, wrapper.Error, wrapper.Data);
            return wrapper is not null ? NormalizarRespuesta(wrapper) : default;
        }

        public async Task<byte[]?> GetBytesAsync(string endpoint)
        {
            try
            {
                var response = await _http.GetAsync($"api/{endpoint}");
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

        private static T? NormalizarRespuesta<T>(ApiResponse<T> wrapper)
        {
            // Los endpoints de acciones (iniciar/completar/eliminar, etc.) responden Ok(ApiResponse.Ok("..."))
            // sin campo data. Para Task<bool> eso se deserializa como false y el cliente reporta fallo aunque
            // la operación sí se realizó. Si success=true y no vino data, asumimos true.
            if (typeof(T) == typeof(bool) && wrapper.Success && EqualityComparer<T>.Default.Equals(wrapper.Data, default!))
                return (T)(object)true;
            return wrapper.Data;
        }

        private async Task Notificar401Async(HttpStatusCode statusCode)
        {
            if (statusCode != HttpStatusCode.Unauthorized || _notifier is null)
                return;
            await _notifier.NotificarAsync();
        }

        private async Task<ApiStatusException<T>> BuildStatusException<T>(HttpStatusCode statusCode, string content)
        {
            await Notificar401Async(statusCode);
            var error = ExtractError(content) ?? $"Error HTTP {(int)statusCode}";
            T? data = default;
            try
            {
                using var doc = JsonDocument.Parse(content);
                if (doc.RootElement.TryGetProperty("data", out var dataNode) && dataNode.ValueKind != JsonValueKind.Null)
                    data = JsonSerializer.Deserialize<T>(dataNode.GetRawText(), _json);
            }
            catch (JsonException)
            {
            }
            return new ApiStatusException<T>(statusCode, error, data);
        }

        private static string? ExtractError(string content)
        {
            try
            {
                using var doc = JsonDocument.Parse(content);
                if (doc.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
                    return error.GetString();
                if (doc.RootElement.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                    return message.GetString();
                if (doc.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                    return title.GetString();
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
