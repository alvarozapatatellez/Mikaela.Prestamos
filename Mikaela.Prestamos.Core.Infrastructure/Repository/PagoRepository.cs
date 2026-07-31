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

        public async Task<Pago?> GetForAnulacionAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(p => p.MetodoPago)
                .Include(p => p.PlanPago)
                .Include(p => p.Moneda)
                .Include(p => p.Distribucion)
                .Include(p => p.Prestamo)
                    .ThenInclude(pr => pr.Cliente)
                .Include(p => p.Prestamo)
                    .ThenInclude(pr => pr.Estado)
                .Include(p => p.Prestamo)
                    .ThenInclude(pr => pr.GestionCobranza)
                .Include(p => p.Prestamo)
                    .ThenInclude(pr => pr.PlanPagos)
                        .ThenInclude(pp => pp.EstadoCuota)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }

        public async Task<Pago?> GetForReciboAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(p => p.MetodoPago)
                .Include(p => p.PlanPago)
                .Include(p => p.Moneda)
                .Include(p => p.Distribucion)
                .Include(p => p.Prestamo)
                    .ThenInclude(pr => pr.Cliente)
                .Include(p => p.Prestamo)
                    .ThenInclude(pr => pr.TipoPrestamo)
                .Include(p => p.Prestamo)
                    .ThenInclude(pr => pr.Contrato)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }

        public async Task<int> CountByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default)
        {
            return await _dbSet.CountAsync(p => p.PrestamoId == prestamoId, cancellationToken);
        }
    }
}
