using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class SolicitudCreditoService : ISolicitudCreditoService
    {
        private readonly IApiService _api;
        public SolicitudCreditoService(IApiService api) => _api = api;

        public Task<List<SolicitudCreditoDto>> GetAllAsync() => _api.GetListAsync<SolicitudCreditoDto>("solicitudescredito");
        public Task<List<SolicitudCreditoDto>> GetMisSolicitudesAsync() => _api.GetListAsync<SolicitudCreditoDto>("solicitudescredito/mis-solicitudes");
        public Task<SolicitudCreditoDto?> GetByIdAsync(Guid id) => _api.GetAsync<SolicitudCreditoDto>($"solicitudescredito/{id}");
        public Task<SolicitudCreditoDto?> CreateAsync(CreateSolicitudCreditoRequest request) => _api.PostAsync<SolicitudCreditoDto>("solicitudescredito", request);
        public Task<SolicitudCreditoDto?> UpdateAsync(Guid id, UpdateSolicitudCreditoRequest request) => _api.PutAsync<SolicitudCreditoDto>($"solicitudescredito/{id}", request);
        public Task<SolicitudCreditoDto?> UpdateOwnAsync(Guid id, UpdateSolicitudCreditoRequest request) => _api.PutAsync<SolicitudCreditoDto>($"solicitudescredito/mis-solicitudes/{id}", request);
        public Task<SolicitudCreditoDto?> SubmitAsync(Guid id) => _api.PostAsync<SolicitudCreditoDto>($"solicitudescredito/{id}/submit", new { });
        public Task<SolicitudCreditoDto?> SubmitOwnAsync(Guid id) => _api.PostAsync<SolicitudCreditoDto>($"solicitudescredito/mis-solicitudes/{id}/submit", new { });
        public Task<PrestamoResultDto?> ApproveAsync(Guid id, AprobarSolicitudCreditoRequest request) => _api.PostAsync<PrestamoResultDto>($"solicitudescredito/{id}/approve", request);
        public Task<bool> RejectAsync(Guid id, RejectSolicitudCreditoRequest request) => _api.PostAsync<bool>($"solicitudescredito/{id}/reject", request);
        public Task<bool> CancelAsync(Guid id) => _api.PostAsync<bool>($"solicitudescredito/{id}/cancel", new { });
        public Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request) => _api.PostAsync<bool>($"solicitudescredito/{id}/assign", request);
        public async Task<SolicitudPendienteResponse?> TieneSolicitudPendienteAsync(Guid clienteId)
        {
            var result = await _api.GetAsync<SolicitudPendienteResponse>($"solicitudescredito/pendientes-por-cliente/{clienteId}");
            return result;
        }

        public async Task<CedulasRegistradasResponse?> ObtenerCedulasRegistradasAsync(Guid clienteId)
        {
            return await _api.GetAsync<CedulasRegistradasResponse>($"solicitudescredito/cliente/{clienteId}/cedulas-registradas");
        }

        public Task<List<SolicitudDocumentoDto>> GetDocumentosAsync(Guid solicitudId) =>
            _api.GetListAsync<SolicitudDocumentoDto>($"solicitudescredito/{solicitudId}/documentos");

        public Task<SolicitudDocumentoDto?> SubirDocumentoAsync(Guid solicitudId, SubirSolicitudDocumentoRequest request) =>
            _api.PostAsync<SolicitudDocumentoDto>($"solicitudescredito/{solicitudId}/documentos", request);

        public Task<bool> EliminarDocumentoAsync(Guid documentoId) =>
            _api.DeleteAsync($"solicitudescredito/documentos/{documentoId}");
    }
}

