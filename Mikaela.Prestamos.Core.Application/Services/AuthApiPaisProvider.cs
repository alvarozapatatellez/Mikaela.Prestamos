using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class AuthApiPaisResponse<T>
    {
        public T Data { get; set; } = default!;
        public int Code { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class AuthApiPaisProvider : IAuthPaisProvider
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<AuthApiPaisProvider> _logger;

        public AuthApiPaisProvider(HttpClient httpClient, ILogger<AuthApiPaisProvider> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<List<PaisDto>> GetAllAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("/api/catalogos/paises");
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Auth API respondio con {StatusCode} al consultar paises", response.StatusCode);
                    return [];
                }

                var result = await response.Content.ReadFromJsonAsync<AuthApiPaisResponse<List<PaisDto>>>();
                return result?.Data ?? [];
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Error de conexion con Auth API al consultar paises");
                return [];
            }
        }

        public async Task<PaisDto?> GetByIdAsync(Guid id)
        {
            try
            {
                var response = await _httpClient.GetAsync($"/api/catalogos/paises/{id}");
                if (!response.IsSuccessStatusCode) return null;

                var result = await response.Content.ReadFromJsonAsync<AuthApiPaisResponse<PaisDto>>();
                return result?.Data;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Error de conexion con Auth API al consultar pais {PaisId}", id);
                return null;
            }
        }
    }
}