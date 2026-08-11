using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class RegistroGestionRepository : BaseRepository<RegistroGestion>, IRegistroGestionRepository
    {
        public RegistroGestionRepository(PrestamosDbContext context) : base(context)
        {
        }

        public async Task<List<RegistroGestion>> GetByGestionCobranzaAsync(Guid gestionCobranzaId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(r => r.TipoGestion)
                .Where(r => r.GestionCobranzaId == gestionCobranzaId)
                .OrderByDescending(r => r.FechaGestion)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<RegistroGestion>> GetByGestorAsync(string gestorId, DateTime desde, DateTime hasta, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(r => r.TipoGestion)
                .Where(r => r.CreatedBy == gestorId && r.FechaGestion >= desde && r.FechaGestion <= hasta)
                .OrderByDescending(r => r.FechaGestion)
                .ToListAsync(cancellationToken);
        }

        public async Task<HashSet<Guid>> GetPrestamoIdsConDesembolsoAsync(CancellationToken cancellationToken = default)
        {
            var ids = await _dbSet
                .Include(r => r.TipoGestion)
                .Include(r => r.GestionCobranza)
                .Where(r => r.TipoGestion != null && r.GestionCobranza != null && r.TipoGestion.Nombre == "Desembolso" && r.Resultado != "Pendiente")
                .Select(r => r.GestionCobranza!.PrestamoId)
                .Distinct()
                .ToListAsync(cancellationToken);
            return new HashSet<Guid>(ids);
        }

        public async Task<List<TipoGestion>> GetTiposGestionByIdsAsync(List<Guid> ids, CancellationToken cancellationToken = default)
        {
            return await _context.Set<TipoGestion>()
                .Where(t => ids.Contains(t.Id) && t.IsActive)
                .ToListAsync(cancellationToken);
        }
    }
}
