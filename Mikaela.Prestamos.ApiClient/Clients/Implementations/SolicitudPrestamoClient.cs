using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;
using Mikaela.Prestamos.ApiClient.Extensions;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Implementations
{
    public class SolicitudPrestamoClient : ISolicitudPrestamoClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public SolicitudPrestamoClient(HttpClient http) => _http = http;

        public async Task<ApiResponse<List<SolicitudPrestamoDto>>> GetAllAsync(CancellationToken ct = default)
        {
            var response = await _http.GetAsync("api/solicitudesprestamo", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener solicitudes");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<SolicitudPrestamoDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<SolicitudPrestamoDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/solicitudesprestamo/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener solicitud");
            return await response.Content.ReadFromJsonAsync<ApiResponse<SolicitudPrestamoDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<SolicitudPrestamoDto>> CreateAsync(CreateSolicitudRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync("api/solicitudesprestamo", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al crear solicitud");
            return await response.Content.ReadFromJsonAsync<ApiResponse<SolicitudPrestamoDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<SolicitudPrestamoDto>> UpdateAsync(Guid id, UpdateSolicitudRequest request, CancellationToken ct = default)
        {
            var response = await _http.PutAsJsonAsync($"api/solicitudesprestamo/{id}", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al actualizar solicitud");
            return await response.Content.ReadFromJsonAsync<ApiResponse<SolicitudPrestamoDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<SolicitudPrestamoDto>> SubmitAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.PostAsync($"api/solicitudesprestamo/{id}/submit", null, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al enviar solicitud");
            return await response.Content.ReadFromJsonAsync<ApiResponse<SolicitudPrestamoDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<PrestamoResultDto>> ApproveAsync(Guid id, AprobarSolicitudRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync($"api/solicitudesprestamo/{id}/approve", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al aprobar solicitud");
            return await response.Content.ReadFromJsonAsync<ApiResponse<PrestamoResultDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> RejectAsync(Guid id, RejectSolicitudRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync($"api/solicitudesprestamo/{id}/reject", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al rechazar solicitud");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> CancelAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.PostAsync($"api/solicitudesprestamo/{id}/cancel", null, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al cancelar solicitud");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }
    }
}