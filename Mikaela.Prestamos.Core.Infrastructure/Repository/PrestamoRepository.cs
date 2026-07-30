using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class PrestamoRepository : BaseRepository<Prestamo>, IPrestamoRepository
    {
        public PrestamoRepository(PrestamosDbContext context) : base(context)
        {
        }

        public async Task<Prestamo?> GetWithPlanPagosAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(p => p.Cliente)
                .Include(p => p.TipoPrestamo)
                .Include(p => p.Estado)
                .Include(p => p.Moneda)
                .Include(p => p.GestionCobranza)
                    .ThenInclude(g => g!.Estado)
                .Include(p => p.PlanPagos)
                    .ThenInclude(pp => pp.EstadoCuota)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }
    }
}
