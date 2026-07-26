using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface ISupervisorGestorService
    {
        Task<List<SupervisorAsignacionDto>> GetAllAssignmentsAsync(CancellationToken cancellationToken = default);
        Task<List<SupervisorAsignacionDto>> GetBySupervisorAsync(CancellationToken cancellationToken = default);
        Task<List<SupervisorAsignacionDto>> GetBySupervisorAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default);
        Task<List<string>> GetSupervisorsBySubordinateAsync(string subordinateAuthUserId, CancellationToken cancellationToken = default);
        Task AssignGestorAsync(string supervisorAuthUserId, string subordinateAuthUserId, CancellationToken cancellationToken = default);
        Task RemoveAssignmentByUsersAsync(string supervisorAuthUserId, string subordinateAuthUserId, CancellationToken cancellationToken = default);
        Task RemoveAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken = default);
        Task<List<string>> GetSupervisedAuthUserIdsAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default);
        Task<List<string>> GetAllSubordinateUserIdsRecursiveAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default);
    }
}
