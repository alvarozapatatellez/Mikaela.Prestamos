using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface ISupervisorRepository : IBaseRepository<Supervisor>
    {
        Task<Supervisor?> GetByAuthUserIdAsync(string authUserId, CancellationToken cancellationToken = default);
        Task<Supervisor?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    }
}
