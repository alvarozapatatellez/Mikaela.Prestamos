using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface ISolicitudCreditoService
    {
        Task<List<SolicitudCreditoDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<List<SolicitudCreditoDto>> GetMisSolicitudesAsync(string gestorId, CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto> CreateAsync(CreateSolicitudCreditoRequest request, string userId, CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto?> UpdateAsync(Guid id, UpdateSolicitudCreditoRequest request, CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto?> UpdateOwnAsync(Guid id, UpdateSolicitudCreditoRequest request, CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto?> SubmitAsync(Guid id, CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto?> SubmitOwnAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PrestamoResultDto?> ApproveAsync(Guid id, AprobarSolicitudCreditoRequest request, string userId, CancellationToken cancellationToken = default);
        Task<bool> RejectAsync(Guid id, string? motivo, CancellationToken cancellationToken = default);
        Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto?> AssignGestorAsync(Guid id, string gestorId, CancellationToken cancellationToken = default);
        Task<SolicitudPendienteDto?> TieneSolicitudPendienteAsync(Guid clienteId, CancellationToken cancellationToken = default);
    }

    public record SolicitudPendienteDto(string Codigo, string EstadoNombre, DateTime CreatedAt);
}
