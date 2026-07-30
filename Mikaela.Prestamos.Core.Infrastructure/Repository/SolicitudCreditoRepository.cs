using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using System.Linq.Expressions;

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
                .Include(s => s.BienesGarantia)
                .Include(s => s.Documentos)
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
                .Include(s => s.BienesGarantia)
                .Include(s => s.Documentos)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<SolicitudCredito>> GetAllWithDetailsAsync(Expression<Func<SolicitudCredito, bool>> predicate, CancellationToken cancellationToken = default)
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
                .Include(s => s.BienesGarantia)
                .Include(s => s.Documentos)
                .Where(predicate)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync(cancellationToken);
        }
    }
}
