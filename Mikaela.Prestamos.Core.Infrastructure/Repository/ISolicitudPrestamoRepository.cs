using Mikaela.Prestamos.Core.Domain.Entities;
using System.Linq.Expressions;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface ISolicitudPrestamoRepository : IBaseRepository<SolicitudPrestamo>
    {
        Task<SolicitudPrestamo?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<SolicitudPrestamo>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);
        Task<List<SolicitudPrestamo>> GetAllWithDetailsAsync(Expression<Func<SolicitudPrestamo, bool>> predicate, CancellationToken cancellationToken = default);
        Task<List<SolicitudPrestamo>> GetByClienteAsync(Guid clienteId, CancellationToken cancellationToken = default);
    }
}
