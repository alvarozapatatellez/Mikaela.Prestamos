using System.Text.Json;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class TorreControlTokenProvider : ITorreControlTokenProvider
    {
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        private readonly HttpClient _http;

        public TorreControlTokenProvider(HttpClient http)
        {
            _http = http;
        }

        public async Task<string?> GetAccessTokenAsync()
        {
            var info = await GetConnectionInfoAsync();
            return info?.AccessToken;
        }

        public async Task<string?> GetHubUrlAsync()
        {
            var info = await GetConnectionInfoAsync();
            return info?.HubUrl;
        }

        private async Task<TorreControlConnectionInfo?> GetConnectionInfoAsync()
        {
            try
            {
                var response = await _http.GetAsync("api/torre-control/token");
                if (!response.IsSuccessStatusCode)
                    return null;

                using var stream = await response.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);
                if (doc.RootElement.TryGetProperty("data", out var data))
                    return JsonSerializer.Deserialize<TorreControlConnectionInfo>(data.GetRawText(), _jsonOptions);

                return JsonSerializer.Deserialize<TorreControlConnectionInfo>(doc.RootElement.GetRawText(), _jsonOptions);
            }
            catch
            {
                return null;
            }
        }
    }
}
