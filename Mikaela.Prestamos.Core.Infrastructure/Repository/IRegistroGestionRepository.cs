using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IRegistroGestionRepository : IBaseRepository<RegistroGestion>
    {
        Task<List<RegistroGestion>> GetByGestionCobranzaAsync(Guid gestionCobranzaId, CancellationToken cancellationToken = default);
        Task<HashSet<Guid>> GetPrestamoIdsConDesembolsoAsync(CancellationToken cancellationToken = default);
    }
}
