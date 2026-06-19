using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface ISolicitudCreditoRepository : IBaseRepository<SolicitudCredito>
    {
        Task<SolicitudCredito?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<SolicitudCredito>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);
    }
}
