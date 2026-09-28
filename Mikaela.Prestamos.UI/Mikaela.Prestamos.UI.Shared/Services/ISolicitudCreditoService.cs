using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ISolicitudCreditoService
    {
        Task<List<SolicitudCreditoDto>> GetAllAsync();
        Task<List<SolicitudCreditoDto>> GetMisSolicitudesAsync();
        Task<SolicitudCreditoDto?> GetByIdAsync(Guid id);
        Task<SolicitudCreditoDto?> CreateAsync(CreateSolicitudCreditoRequest request);
        Task<SolicitudCreditoDto?> UpdateAsync(Guid id, UpdateSolicitudCreditoRequest request);
        Task<SolicitudCreditoDto?> UpdateOwnAsync(Guid id, UpdateSolicitudCreditoRequest request);
        Task<SolicitudCreditoDto?> SubmitAsync(Guid id);
        Task<SolicitudCreditoDto?> SubmitOwnAsync(Guid id);
        Task<PrestamoResultDto?> ApproveAsync(Guid id, AprobarSolicitudCreditoRequest request);
        Task<bool> RejectAsync(Guid id, RejectSolicitudCreditoRequest request);
        Task<bool> CancelAsync(Guid id);
        Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request);
        Task<SolicitudPendienteResponse?> TieneSolicitudPendienteAsync(Guid clienteId);
        Task<CedulasRegistradasResponse?> ObtenerCedulasRegistradasAsync(Guid clienteId);
        Task<List<SolicitudDocumentoDto>> GetDocumentosAsync(Guid solicitudId);
        Task<SolicitudDocumentoDto?> SubirDocumentoAsync(Guid solicitudId, SubirSolicitudDocumentoRequest request);
        Task<bool> EliminarDocumentoAsync(Guid documentoId);
    }

    public record SolicitudPendienteResponse(bool TienePendiente, SolicitudPendienteInfo? Solicitud);
    public record SolicitudPendienteInfo(string Codigo, string EstadoNombre, DateTime CreatedAt);

    /// <summary>Fotos de cédula que el cliente ya tiene registradas; la renovación las reutiliza.</summary>
    public record CedulasRegistradasResponse(bool CedulaFrontal, bool CedulaPosterior);
}
