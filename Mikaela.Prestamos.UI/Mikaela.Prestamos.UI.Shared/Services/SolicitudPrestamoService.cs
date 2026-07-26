using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class SolicitudPrestamoService : ISolicitudPrestamoService
    {
        private readonly IApiService _api;
        public SolicitudPrestamoService(IApiService api) => _api = api;

        public Task<List<SolicitudPrestamoDto>> GetAllAsync() => _api.GetListAsync<SolicitudPrestamoDto>("solicitudesprestamo");
        public Task<SolicitudPrestamoDto?> GetByIdAsync(Guid id) => _api.GetAsync<SolicitudPrestamoDto>($"solicitudesprestamo/{id}");
        public Task<SolicitudPrestamoDto?> CreateAsync(CreateSolicitudRequest request) => _api.PostAsync<SolicitudPrestamoDto>("solicitudesprestamo", request);
        public Task<SolicitudPrestamoDto?> UpdateAsync(Guid id, UpdateSolicitudRequest request) => _api.PutAsync<SolicitudPrestamoDto>($"solicitudesprestamo/{id}", request);
        public Task<SolicitudPrestamoDto?> SubmitAsync(Guid id) => _api.PostAsync<SolicitudPrestamoDto>($"solicitudesprestamo/{id}/submit", new { });
        public Task<PrestamoResultDto?> ApproveAsync(Guid id, AprobarSolicitudRequest request) => _api.PostAsync<PrestamoResultDto>($"solicitudesprestamo/{id}/approve", request);
        public Task<bool> RejectAsync(Guid id, RejectSolicitudRequest request) => _api.PostAsync<bool>($"solicitudesprestamo/{id}/reject", request);
        public Task<bool> CancelAsync(Guid id) => _api.PostAsync<bool>($"solicitudesprestamo/{id}/cancel", new { });
        public Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request) => _api.PostAsync<bool>($"solicitudesprestamo/{id}/assign-gestor", request);
    }
}
