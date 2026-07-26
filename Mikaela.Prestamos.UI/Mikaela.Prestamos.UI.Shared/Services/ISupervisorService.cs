using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ISupervisorService
    {
        Task<List<SupervisorDto>> GetAllAsync();
        Task<SupervisorDto?> GetByIdAsync(Guid id);
        Task<SupervisorDto> CreateAsync(CreateSupervisorRequest request);
        Task<SupervisorDto> CreateWithUserAsync(CreateSupervisorWithUserRequest request);
        Task<SupervisorDto> UpdateAsync(Guid id, UpdateSupervisorRequest request);
        Task<bool> DeleteAsync(Guid id);
    }
}
