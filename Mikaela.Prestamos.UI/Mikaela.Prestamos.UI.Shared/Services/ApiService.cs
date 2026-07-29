using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class ApiService : IApiService
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public ApiService(HttpClient http)
        {
            _http = http;
        }

        public async Task<T?> GetAsync<T>(string endpoint)
        {
            var response = await _http.GetAsync($"api/proxy/{endpoint}");
            response.EnsureSuccessStatusCode();
            var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(_json);
            return wrapper is not null ? wrapper.Data : default;
        }

        public async Task<List<T>> GetListAsync<T>(string endpoint)
        {
            var response = await _http.GetAsync($"api/proxy/{endpoint}");
            response.EnsureSuccessStatusCode();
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
            response.EnsureSuccessStatusCode();
            var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(_json);
            if (wrapper is not null && !wrapper.Success && !string.IsNullOrEmpty(wrapper.Error))
                throw new InvalidOperationException(wrapper.Error);
            return wrapper is not null ? wrapper.Data : default;
        }

        public async Task<T?> PutAsync<T>(string endpoint, object data)
        {
            var response = await _http.PutAsJsonAsync($"api/proxy/{endpoint}", data);
            response.EnsureSuccessStatusCode();
            var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(_json);
            if (wrapper is not null && !wrapper.Success && !string.IsNullOrEmpty(wrapper.Error))
                throw new InvalidOperationException(wrapper.Error);
            return wrapper is not null ? wrapper.Data : default;
        }

        public async Task<bool> DeleteAsync(string endpoint)
        {
            var response = await _http.DeleteAsync($"api/proxy/{endpoint}");
            return response.IsSuccessStatusCode;
        }

        private class ApiResponse<T>
        {
            public bool Success { get; set; }
            public T? Data { get; set; }
            public string? Error { get; set; }
        }
    }
}