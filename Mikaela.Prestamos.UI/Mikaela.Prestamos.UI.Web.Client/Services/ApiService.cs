using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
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
            var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<List<T>>>(_json);
            return wrapper?.Data ?? [];
        }

        public async Task<T?> PostAsync<T>(string endpoint, object data)
        {
            var response = await _http.PostAsJsonAsync($"api/proxy/{endpoint}", data);
            response.EnsureSuccessStatusCode();
            var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(_json);
            return wrapper is not null ? wrapper.Data : default;
        }

        public async Task<T?> PutAsync<T>(string endpoint, object data)
        {
            var response = await _http.PutAsJsonAsync($"api/proxy/{endpoint}", data);
            response.EnsureSuccessStatusCode();
            var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(_json);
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