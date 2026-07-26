using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class UserSupervisionAssignmentRepository : BaseRepository<UserSupervisionAssignment>, IUserSupervisionAssignmentRepository
    {
        public UserSupervisionAssignmentRepository(PrestamosDbContext context) : base(context)
        {
        }

        public async Task<List<UserSupervisionAssignment>> GetAllAssignmentsAsync(CancellationToken cancellationToken = default)
        {
            return await _dbSet.ToListAsync(cancellationToken);
        }

        public async Task<List<string>> GetSupervisedAuthUserIdsAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Where(s => s.SupervisorAuthUserId == supervisorAuthUserId)
                .Select(s => s.SubordinateAuthUserId)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<string>> GetSupervisorAuthUserIdsAsync(string subordinateAuthUserId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Where(s => s.SubordinateAuthUserId == subordinateAuthUserId)
                .Select(s => s.SupervisorAuthUserId)
                .ToListAsync(cancellationToken);
        }

        public async Task<bool> ExistsAsync(string supervisorAuthUserId, string subordinateAuthUserId, CancellationToken cancellationToken = default)
        {
            return await _dbSet.AnyAsync(s =>
                s.SupervisorAuthUserId == supervisorAuthUserId &&
                s.SubordinateAuthUserId == subordinateAuthUserId, cancellationToken);
        }

        public async Task<List<UserSupervisionAssignment>> GetBySupervisorAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Where(s => s.SupervisorAuthUserId == supervisorAuthUserId)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<UserSupervisionAssignment>> GetBySubordinateAsync(string subordinateAuthUserId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Where(s => s.SubordinateAuthUserId == subordinateAuthUserId)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<string>> GetAllSubordinateAuthUserIdsRecursiveAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default)
        {
            var result = new List<string>();
            var visited = new HashSet<string>();
            var queue = new Queue<string>();
            queue.Enqueue(supervisorAuthUserId);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var direct = await _dbSet
                    .Where(s => s.SupervisorAuthUserId == current)
                    .Select(s => s.SubordinateAuthUserId)
                    .ToListAsync(cancellationToken);

                foreach (var id in direct)
                {
                    if (visited.Add(id))
                    {
                        result.Add(id);
                        queue.Enqueue(id);
                    }
                }
            }

            return result;
        }

        public async Task<int> CountDistinctSupervisorsAsync(CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Select(s => s.SupervisorAuthUserId)
                .Distinct()
                .CountAsync(cancellationToken);
        }

        public async Task<int> GetSupervisionDepthAsync(string authUserId, CancellationToken cancellationToken = default)
        {
            var visited = new HashSet<string>();
            var current = authUserId;
            var depth = 0;

            while (true)
            {
                var supervisors = await _dbSet
                    .Where(s => s.SubordinateAuthUserId == current)
                    .Select(s => s.SupervisorAuthUserId)
                    .ToListAsync(cancellationToken);

                var directSupervisor = supervisors.FirstOrDefault();
                if (directSupervisor == null || !visited.Add(directSupervisor))
                    break;

                current = directSupervisor;
                depth++;
            }

            return depth;
        }
    }
}
