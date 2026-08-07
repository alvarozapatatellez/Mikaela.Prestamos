using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class GestionClienteRepository : BaseRepository<GestionCliente>, IGestionClienteRepository
    {
        public GestionClienteRepository(PrestamosDbContext context) : base(context)
        {
        }

        public override async Task<List<GestionCliente>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Cliente)
                .Include(g => g.Prestamo)
                .Include(g => g.TipoGestion)
                .Include(g => g.Estado)
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public override async Task<List<GestionCliente>> GetAllAsync(Expression<Func<GestionCliente, bool>> predicate, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Cliente)
                .Include(g => g.Prestamo)
                .Include(g => g.TipoGestion)
                .Include(g => g.Estado)
                .Where(predicate)
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<GestionCliente?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Cliente)
                .Include(g => g.Prestamo)
                .Include(g => g.TipoGestion)
                .Include(g => g.Estado)
                .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        }

        public async Task<List<GestionCliente>> GetByClienteAsync(Guid clienteId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Cliente)
                .Include(g => g.Prestamo)
                .Include(g => g.TipoGestion)
                .Include(g => g.Estado)
                .Where(g => g.ClienteId == clienteId)
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<GestionCliente>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Cliente)
                .Include(g => g.Prestamo)
                .Include(g => g.TipoGestion)
                .Include(g => g.Estado)
                .Where(g => g.GestorId == gestorId)
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<GestionCliente>> GetPendientesAsync(CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(g => g.Cliente)
                .Include(g => g.Prestamo)
                .Include(g => g.TipoGestion)
                .Include(g => g.Estado)
                .Where(g => g.Estado.Nombre == "Pendiente" || g.Estado.Nombre == "EnCurso")
                .OrderBy(g => g.FechaProgramada)
                .ThenByDescending(g => g.Prioridad)
                .ToListAsync(cancellationToken);
        }
    }
}
