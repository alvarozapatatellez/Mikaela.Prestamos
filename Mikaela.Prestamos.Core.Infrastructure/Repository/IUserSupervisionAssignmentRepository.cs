using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IUserSupervisionAssignmentRepository : IBaseRepository<UserSupervisionAssignment>
    {
        Task<List<UserSupervisionAssignment>> GetAllAssignmentsAsync(CancellationToken cancellationToken = default);
        Task<List<string>> GetSupervisedAuthUserIdsAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default);
        Task<List<string>> GetSupervisorAuthUserIdsAsync(string subordinateAuthUserId, CancellationToken cancellationToken = default);
        Task<bool> ExistsAsync(string supervisorAuthUserId, string subordinateAuthUserId, CancellationToken cancellationToken = default);
        Task<List<UserSupervisionAssignment>> GetBySupervisorAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default);
        Task<List<UserSupervisionAssignment>> GetBySubordinateAsync(string subordinateAuthUserId, CancellationToken cancellationToken = default);
        Task<List<string>> GetAllSubordinateAuthUserIdsRecursiveAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default);
        Task<int> CountDistinctSupervisorsAsync(CancellationToken cancellationToken = default);
        Task<int> GetSupervisionDepthAsync(string authUserId, CancellationToken cancellationToken = default);
    }
}
