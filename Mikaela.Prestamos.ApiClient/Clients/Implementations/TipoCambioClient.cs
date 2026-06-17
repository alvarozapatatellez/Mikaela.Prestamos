using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;
using Mikaela.Prestamos.ApiClient.Extensions;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Implementations
{
    public class TipoCambioClient : ITipoCambioClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public TipoCambioClient(HttpClient http) => _http = http;

        public async Task<ApiResponse<List<TipoCambioDto>>> GetAllAsync(CancellationToken ct = default)
        {
            var response = await _http.GetAsync("api/tiposcambio", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener tipos de cambio");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<TipoCambioDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<TipoCambioDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/tiposcambio/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener tipo de cambio");
            return await response.Content.ReadFromJsonAsync<ApiResponse<TipoCambioDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<TipoCambioDto>> CreateAsync(CreateTipoCambioRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync("api/tiposcambio", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al crear tipo de cambio");
            return await response.Content.ReadFromJsonAsync<ApiResponse<TipoCambioDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<TipoCambioDto>> UpdateAsync(Guid id, UpdateTipoCambioRequest request, CancellationToken ct = default)
        {
            var response = await _http.PutAsJsonAsync($"api/tiposcambio/{id}", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al actualizar tipo de cambio");
            return await response.Content.ReadFromJsonAsync<ApiResponse<TipoCambioDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.DeleteAsync($"api/tiposcambio/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al eliminar tipo de cambio");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<ConversionResultDto>> ConvertAsync(ConversionRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync("api/tiposcambio/convertir", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al convertir");
            return await response.Content.ReadFromJsonAsync<ApiResponse<ConversionResultDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }
    }
}