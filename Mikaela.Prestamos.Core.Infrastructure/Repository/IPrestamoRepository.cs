using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IPrestamoRepository : IBaseRepository<Prestamo>
    {
        Task<Prestamo?> GetWithPlanPagosAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
