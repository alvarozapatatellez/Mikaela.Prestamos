using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class GestionCobranzaRepository : BaseRepository<GestionCobranza>, IGestionCobranzaRepository
    {
        public GestionCobranzaRepository(PrestamosDbContext context) : base(context)
        {
        }

        public override async Task<List<GestionCobranza>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Prestamo)
                    .ThenInclude(p => p.Cliente)
                .Include(g => g.Estado)
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public override async Task<List<GestionCobranza>> GetAllAsync(Expression<Func<GestionCobranza, bool>> predicate, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Prestamo)
                    .ThenInclude(p => p.Cliente)
                .Include(g => g.Estado)
                .Where(predicate)
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<GestionCobranza?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Prestamo)
                    .ThenInclude(p => p.Cliente)
                .Include(g => g.Estado)
                .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        }

        public async Task<List<GestionCobranza>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Prestamo)
                    .ThenInclude(p => p.Cliente)
                .Include(g => g.Estado)
                .Where(g => g.GestorId == gestorId)
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<GestionCobranza>> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Prestamo)
                    .ThenInclude(p => p.Cliente)
                .Include(g => g.Estado)
                .Where(g => g.PrestamoId == prestamoId)
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync(cancellationToken);
        }
    }
}
