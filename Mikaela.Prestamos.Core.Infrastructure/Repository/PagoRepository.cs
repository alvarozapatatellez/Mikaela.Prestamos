using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class PagoRepository : BaseRepository<Pago>, IPagoRepository
    {
        public PagoRepository(PrestamosDbContext context) : base(context)
        {
        }

        public async Task<List<Pago>> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(p => p.MetodoPago)
                .Include(p => p.PlanPago)
                .Include(p => p.Moneda)
                .Where(p => p.PrestamoId == prestamoId)
                .OrderByDescending(p => p.FechaPago)
                .ToListAsync(cancellationToken);
        }

        public async Task<Pago?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(p => p.MetodoPago)
                .Include(p => p.PlanPago)
                .Include(p => p.Moneda)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }
    }
}
