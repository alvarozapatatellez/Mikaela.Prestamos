using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using System.Linq.Expressions;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class SolicitudPrestamoRepository : BaseRepository<SolicitudPrestamo>, ISolicitudPrestamoRepository
    {
        public SolicitudPrestamoRepository(PrestamosDbContext context) : base(context)
        {
        }

        public async Task<SolicitudPrestamo?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(s => s.Cliente)
                    .ThenInclude(c => c.TipoDocumento)
                .Include(s => s.TipoPrestamo)
                .Include(s => s.Estado)
                .Include(s => s.Moneda)
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        }

        public async Task<List<SolicitudPrestamo>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(s => s.Cliente)
                    .ThenInclude(c => c.TipoDocumento)
                .Include(s => s.TipoPrestamo)
                .Include(s => s.Estado)
                .Include(s => s.Moneda)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<SolicitudPrestamo>> GetAllWithDetailsAsync(Expression<Func<SolicitudPrestamo, bool>> predicate, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(s => s.Cliente)
                    .ThenInclude(c => c.TipoDocumento)
                .Include(s => s.TipoPrestamo)
                .Include(s => s.Estado)
                .Include(s => s.Moneda)
                .Where(predicate)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<SolicitudPrestamo>> GetByClienteAsync(Guid clienteId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(s => s.TipoPrestamo)
                .Include(s => s.Estado)
                .Where(s => s.ClienteId == clienteId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync(cancellationToken);
        }
    }
}
