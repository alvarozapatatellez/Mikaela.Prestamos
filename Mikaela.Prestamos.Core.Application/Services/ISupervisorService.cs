using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface ISupervisorService
    {
        Task<List<SupervisorDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<SupervisorDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<SupervisorDto> CreateAsync(CreateSupervisorRequest request, CancellationToken cancellationToken = default);
        Task<SupervisorDto?> UpdateAsync(Guid id, UpdateSupervisorRequest request, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
