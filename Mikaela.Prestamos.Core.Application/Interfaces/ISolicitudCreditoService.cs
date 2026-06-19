using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface ISolicitudCreditoService
    {
        Task<List<SolicitudCreditoDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto> CreateAsync(CreateSolicitudCreditoRequest request, string userId, CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto?> UpdateAsync(Guid id, UpdateSolicitudCreditoRequest request, CancellationToken cancellationToken = default);
        Task<bool> SubmitAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PrestamoResultDto?> ApproveAsync(Guid id, AprobarSolicitudCreditoRequest request, string userId, CancellationToken cancellationToken = default);
        Task<bool> RejectAsync(Guid id, string? motivo, CancellationToken cancellationToken = default);
        Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
