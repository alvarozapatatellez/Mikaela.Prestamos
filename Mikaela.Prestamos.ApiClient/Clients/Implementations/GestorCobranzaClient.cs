using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;
using Mikaela.Prestamos.ApiClient.Extensions;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Implementations
{
    public class GestorCobranzaClient : IGestorCobranzaClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public GestorCobranzaClient(HttpClient http) => _http = http;

        public async Task<ApiResponse<List<GestorCobranzaDto>>> GetAllAsync(CancellationToken ct = default)
        {
            var response = await _http.GetAsync("api/gestorescobranza", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener gestores");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<GestorCobranzaDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<GestorCobranzaDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/gestorescobranza/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener gestor");
            return await response.Content.ReadFromJsonAsync<ApiResponse<GestorCobranzaDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<GestorCobranzaDto>> CreateAsync(CreateGestorCobranzaRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync("api/gestorescobranza", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al crear gestor");
            return await response.Content.ReadFromJsonAsync<ApiResponse<GestorCobranzaDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<GestorCobranzaDto>> CreateWithUserAsync(CreateGestorWithUserRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync("api/gestorescobranza/with-user", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al crear gestor con usuario");
            return await response.Content.ReadFromJsonAsync<ApiResponse<GestorCobranzaDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<GestorCobranzaDto>> UpdateAsync(Guid id, UpdateGestorCobranzaRequest request, CancellationToken ct = default)
        {
            var response = await _http.PutAsJsonAsync($"api/gestorescobranza/{id}", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al actualizar gestor");
            return await response.Content.ReadFromJsonAsync<ApiResponse<GestorCobranzaDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.DeleteAsync($"api/gestorescobranza/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al eliminar gestor");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }
    }
}