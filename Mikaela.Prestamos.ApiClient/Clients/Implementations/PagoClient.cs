using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;
using Mikaela.Prestamos.ApiClient.Extensions;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Implementations
{
    public class PagoClient : IPagoClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public PagoClient(HttpClient http) => _http = http;

        public async Task<ApiResponse<List<PagoDto>>> GetByPrestamoAsync(Guid prestamoId, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/pagos/prestamo/{prestamoId}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener pagos");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<PagoDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<PagoDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/pagos/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener pago");
            return await response.Content.ReadFromJsonAsync<ApiResponse<PagoDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<PagoResultDto>> RegistrarAsync(CreatePagoRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync("api/pagos/registrar", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al registrar pago");
            return await response.Content.ReadFromJsonAsync<ApiResponse<PagoResultDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }
    }
}