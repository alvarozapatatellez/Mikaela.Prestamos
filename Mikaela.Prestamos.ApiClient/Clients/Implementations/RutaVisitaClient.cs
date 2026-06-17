using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;
using Mikaela.Prestamos.ApiClient.Extensions;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Implementations
{
    public class RutaVisitaClient : IRutaVisitaClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public RutaVisitaClient(HttpClient http) => _http = http;

        public async Task<ApiResponse<List<RutaVisitaDto>>> GetByGestorAsync(Guid gestorId, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/ rutasvisita/gestor/{gestorId}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener rutas del gestor");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<RutaVisitaDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<List<RutaVisitaDto>>> GetByFechaAsync(DateTime fecha, CancellationToken ct = default)
        {
            var dateStr = fecha.ToString("yyyy-MM-dd");
            var response = await _http.GetAsync($"api/rutasvisita/fecha/{dateStr}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener rutas por fecha");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<RutaVisitaDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<RutaVisitaDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/rutasvisita/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener ruta");
            return await response.Content.ReadFromJsonAsync<ApiResponse<RutaVisitaDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<RutaVisitaDto>> CreateAsync(CreateRutaVisitaRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync("api/rutasvisita", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al crear ruta");
            return await response.Content.ReadFromJsonAsync<ApiResponse<RutaVisitaDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> IniciarRutaAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.PostAsync($"api/rutasvisita/{id}/iniciar", null, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al iniciar ruta");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> CompletarRutaAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.PostAsync($"api/rutasvisita/{id}/completar", null, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al completar ruta");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> CancelarRutaAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.PostAsync($"api/rutasvisita/{id}/cancelar", null, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al cancelar ruta");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> IniciarVisitaAsync(Guid agendaId, IniciarVisitaRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync($"api/rutasvisita/visitas/{agendaId}/iniciar", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al iniciar visita");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> CompletarVisitaAsync(Guid agendaId, CompletarVisitaRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync($"api/rutasvisita/visitas/{agendaId}/completar", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al completar visita");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> ConfirmarVisitaAsync(Guid agendaId, CancellationToken ct = default)
        {
            var response = await _http.PostAsync($"api/rutasvisita/visitas/{agendaId}/confirmar", null, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al confirmar visita");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }
    }
}