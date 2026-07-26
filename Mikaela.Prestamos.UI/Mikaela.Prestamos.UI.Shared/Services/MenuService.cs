using System.Net.Http.Json;
using System.Text.Json;
using Merakodesoft.Auth.Contracts.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class MenuService : IMenuService
    {
        private readonly HttpClient _httpClient;
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        public MenuService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<NavigationModuleDto>> GetNavigationAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("api/navigation");
                if (!response.IsSuccessStatusCode) return new();

                var content = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
                if (content.TryGetProperty("data", out var data))
                    return JsonSerializer.Deserialize<List<NavigationModuleDto>>(data.GetRawText(), _jsonOptions) ?? new();

                return new();
            }
            catch
            {
                return new();
            }
        }

        public async Task<List<NavigationProductGroupDto>> GetNavigationForAssignmentAsync(Guid? tenantId = null)
        {
            try
            {
                var query = "api/navigation/for-assignment";
                if (tenantId.HasValue)
                    query += $"?tenantId={tenantId}";

                var response = await _httpClient.GetAsync(query);
                if (!response.IsSuccessStatusCode) return new();

                var content = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
                if (content.TryGetProperty("data", out var data))
                    return JsonSerializer.Deserialize<List<NavigationProductGroupDto>>(data.GetRawText(), _jsonOptions) ?? new();

                return new();
            }
            catch
            {
                return new();
            }
        }
    }
}
