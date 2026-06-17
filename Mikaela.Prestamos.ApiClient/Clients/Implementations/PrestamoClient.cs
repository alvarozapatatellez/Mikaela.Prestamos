using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;
using Mikaela.Prestamos.ApiClient.Extensions;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Implementations
{
    public class PrestamoClient : IPrestamoClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public PrestamoClient(HttpClient http) => _http = http;

        public async Task<ApiResponse<List<PrestamoListDto>>> GetAllAsync(CancellationToken ct = default)
        {
            var response = await _http.GetAsync("api/prestamos", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener préstamos");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<PrestamoListDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<PrestamoDetalleDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/prestamos/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener préstamo");
            return await response.Content.ReadFromJsonAsync<ApiResponse<PrestamoDetalleDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<List<PrestamoListDto>>> GetByClienteAsync(Guid clienteId, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/prestamos/cliente/{clienteId}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener préstamos del cliente");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<PrestamoListDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }
    }
}