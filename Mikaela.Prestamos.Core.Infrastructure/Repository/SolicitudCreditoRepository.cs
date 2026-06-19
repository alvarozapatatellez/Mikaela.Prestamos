using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class SolicitudCreditoRepository : BaseRepository<SolicitudCredito>, ISolicitudCreditoRepository
    {
        public SolicitudCreditoRepository(PrestamosDbContext context) : base(context) { }

        public async Task<SolicitudCredito?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(s => s.Cliente)
                    .ThenInclude(c => c!.TipoDocumento)
                .Include(s => s.TipoDocumento)
                .Include(s => s.TipoCuota)
                .Include(s => s.TipoCuotaAprobado)
                .Include(s => s.TipoPrestamo)
                .Include(s => s.Moneda)
                .Include(s => s.Estado)
                .Include(s => s.Prestamo)
                    .ThenInclude(p => p!.Contrato)
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        }

        public async Task<List<SolicitudCredito>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(s => s.Cliente)
                    .ThenInclude(c => c!.TipoDocumento)
                .Include(s => s.TipoDocumento)
                .Include(s => s.TipoCuota)
                .Include(s => s.TipoCuotaAprobado)
                .Include(s => s.TipoPrestamo)
                .Include(s => s.Moneda)
                .Include(s => s.Estado)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync(cancellationToken);
        }
    }
}
