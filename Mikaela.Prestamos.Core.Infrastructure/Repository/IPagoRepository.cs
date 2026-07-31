using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IPagoRepository : IBaseRepository<Pago>
    {
        Task<List<Pago>> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default);
        Task<Pago?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
        Task<Pago?> GetForAnulacionAsync(Guid id, CancellationToken cancellationToken = default);
        Task<Pago?> GetForReciboAsync(Guid id, CancellationToken cancellationToken = default);
        Task<int> CountByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default);
    }
}
