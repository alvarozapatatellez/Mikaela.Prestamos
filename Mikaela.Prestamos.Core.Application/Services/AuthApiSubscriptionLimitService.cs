using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class AuthApiSubscriptionLimitService : ISubscriptionLimitService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<AuthApiSubscriptionLimitService> _logger;
        private Dictionary<string, int>? _cachedLimits;
        private DateTime _cacheExpiry;

        public AuthApiSubscriptionLimitService(HttpClient httpClient, ILogger<AuthApiSubscriptionLimitService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        private async Task<Dictionary<string, int>> FetchLimitsAsync()
        {
            if (_cachedLimits != null && DateTime.UtcNow < _cacheExpiry)
                return _cachedLimits;

            try
            {
                var response = await _httpClient.GetAsync("/api/subscription-features/active-by-product?productCode=prestamos");
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Auth API respondio con {StatusCode} al consultar limites", response.StatusCode);
                    return [];
                }

                var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
                if (!envelope.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                    return [];

                var limits = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in data.EnumerateArray())
                {
                    var featureKey = item.TryGetProperty("featureKey", out var fk) ? fk.GetString() : null;

                    // Semantica de trialLimit: ausente = sin limite, -1 = ilimitado,
                    // 0 = limite en cero (bloquea la accion) y >0 = tope numerico.
                    int? trialLimit = item.TryGetProperty("trialLimit", out var tl) && tl.ValueKind == JsonValueKind.Number
                        ? tl.GetInt32()
                        : null;

                    if (!string.IsNullOrEmpty(featureKey) && trialLimit is >= 0)
                        limits[featureKey] = trialLimit.GetValueOrDefault();
                }

                _cachedLimits = limits;
                _cacheExpiry = DateTime.UtcNow.AddMinutes(5);
                return limits;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Error de conexion con Auth API al consultar limites");
                return [];
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Error al deserializar respuesta de Auth API");
                return [];
            }
        }

        public async Task<int?> GetLimitAsync(string featureKey)
        {
            var limits = await FetchLimitsAsync();
            return limits.TryGetValue(featureKey, out var limit) ? limit : null;
        }

        public async Task<bool> CheckLimitAsync(string featureKey, int currentUsage)
        {
            var limit = await GetLimitAsync(featureKey);
            return limit == null || currentUsage < limit.Value;
        }

        public async Task<Dictionary<string, int>> GetAllLimitsAsync()
        {
            return await FetchLimitsAsync();
        }
    }
}
