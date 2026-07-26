using Mikaela.Prestamos.Core.Domain.Entities;
using System.Linq.Expressions;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface ISolicitudCreditoRepository : IBaseRepository<SolicitudCredito>
    {
        Task<SolicitudCredito?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<SolicitudCredito>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);
        Task<List<SolicitudCredito>> GetAllWithDetailsAsync(Expression<Func<SolicitudCredito, bool>> predicate, CancellationToken cancellationToken = default);
    }
}
