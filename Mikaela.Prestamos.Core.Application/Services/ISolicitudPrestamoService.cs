using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface ISolicitudPrestamoService
    {
        Task<List<SolicitudPrestamoDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<SolicitudPrestamoDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<SolicitudPrestamoDto> CreateAsync(CreateSolicitudRequest request, string userId, CancellationToken cancellationToken = default);
        Task<SolicitudPrestamoDto?> UpdateAsync(Guid id, UpdateSolicitudRequest request, CancellationToken cancellationToken = default);
        Task<bool> SubmitAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PrestamoResultDto?> ApproveAsync(Guid id, AprobarSolicitudRequest request, string userId, CancellationToken cancellationToken = default);
        Task<bool> RejectAsync(Guid id, string? motivo, CancellationToken cancellationToken = default);
        Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default);
        Task<SolicitudPrestamoDto?> AssignGestorAsync(Guid id, string gestorId, CancellationToken cancellationToken = default);
    }
}
