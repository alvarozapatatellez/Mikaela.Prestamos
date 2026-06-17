using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IGestionCobranzaRepository : IBaseRepository<GestionCobranza>
    {
        Task<GestionCobranza?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<GestionCobranza>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default);
        Task<List<GestionCobranza>> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default);
    }
}
