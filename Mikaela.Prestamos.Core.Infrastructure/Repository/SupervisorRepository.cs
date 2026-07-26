using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class SupervisorRepository : BaseRepository<Supervisor>, ISupervisorRepository
    {
        public SupervisorRepository(PrestamosDbContext context) : base(context)
        {
        }

        public async Task<Supervisor?> GetByAuthUserIdAsync(string authUserId, CancellationToken cancellationToken = default)
        {
            return await _dbSet.FirstOrDefaultAsync(s => s.AuthUserId == authUserId, cancellationToken);
        }

        public async Task<Supervisor?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        {
            return await _dbSet.FirstOrDefaultAsync(s => s.Email == email, cancellationToken);
        }
    }
}
