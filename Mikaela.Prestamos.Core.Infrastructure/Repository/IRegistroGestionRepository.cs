using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IRegistroGestionRepository : IBaseRepository<RegistroGestion>
    {
        Task<List<RegistroGestion>> GetByGestionCobranzaAsync(Guid gestionCobranzaId, CancellationToken cancellationToken = default);

        /// <summary>Trazabilidad completa de un gestor (por CreatedBy = AuthUserId) en un período.</summary>
        Task<List<RegistroGestion>> GetByGestorAsync(string gestorId, DateTime desde, DateTime hasta, CancellationToken cancellationToken = default);
        Task<HashSet<Guid>> GetPrestamoIdsConDesembolsoAsync(CancellationToken cancellationToken = default);
        Task<List<TipoGestion>> GetTiposGestionByIdsAsync(List<Guid> ids, CancellationToken cancellationToken = default);
    }
}
