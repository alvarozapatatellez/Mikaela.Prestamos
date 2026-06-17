using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;
using Mikaela.Prestamos.ApiClient.Extensions;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Implementations
{
    public class GestionCobranzaClient : IGestionCobranzaClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public GestionCobranzaClient(HttpClient http) => _http = http;

        public async Task<ApiResponse<List<GestionCobranzaDto>>> GetAllAsync(CancellationToken ct = default)
        {
            var response = await _http.GetAsync("api/gestionescobranza", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener gestiones");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<GestionCobranzaDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<GestionCobranzaDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/gestionescobranza/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener gestión");
            return await response.Content.ReadFromJsonAsync<ApiResponse<GestionCobranzaDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<List<GestionCobranzaDto>>> GetByGestorAsync(Guid gestorId, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/gestionescobranza/gestor/{gestorId}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener gestiones del gestor");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<GestionCobranzaDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<List<GestionCobranzaDto>>> GetByPrestamoAsync(Guid prestamoId, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/gestionescobranza/prestamo/{prestamoId}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener gestiones del préstamo");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<GestionCobranzaDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<GestionCobranzaDto>> CreateAsync(CreateGestionCobranzaRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync("api/gestionescobranza", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al crear gestión");
            return await response.Content.ReadFromJsonAsync<ApiResponse<GestionCobranzaDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> AsignarGestorAsync(Guid id, AsignarGestorRequest request, CancellationToken ct = default)
        {
            var response = await _http.PatchAsJsonAsync($"api/gestionescobranza/{id}/asignar-gestor", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al asignar gestor");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<List<RegistroGestionDto>>> GetRegistrosAsync(Guid gestionId, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/gestionescobranza/{gestionId}/registros", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener registros");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<RegistroGestionDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<RegistroGestionDto>> CreateRegistroAsync(Guid gestionId, CreateRegistroGestionRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync($"api/gestionescobranza/{gestionId}/registros", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al crear registro");
            return await response.Content.ReadFromJsonAsync<ApiResponse<RegistroGestionDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }
    }
}