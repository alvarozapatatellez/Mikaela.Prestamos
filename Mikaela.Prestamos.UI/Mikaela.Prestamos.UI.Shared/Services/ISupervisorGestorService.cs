using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ISupervisorGestorService
    {
        Task<List<SupervisorAsignacionDto>> GetAllAsync();
        Task<List<SupervisorAsignacionDto>> GetBySupervisorAsync(string supervisorAuthUserId);
        Task<List<SupervisorInfoDto>> GetSupervisorsOfGestorAsync(string gestorAuthUserId);
        Task<bool> AssignGestorAsync(AssignSupervisorGestorRequest request);
        Task<bool> RemoveAssignmentAsync(Guid id);
        Task<bool> RemoveAssignmentByUsersAsync(string supervisorAuthUserId, string subordinateAuthUserId);
    }
}
