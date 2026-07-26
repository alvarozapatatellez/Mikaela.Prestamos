using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using System.Linq.Expressions;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class ClienteRepository : BaseRepository<Cliente>, IClienteRepository
    {
        public ClienteRepository(PrestamosDbContext context) : base(context)
        {
        }

        public override async Task<Cliente?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(c => c.TipoDocumento)
                .Include(c => c.TipoPersona)
                .Include(c => c.Clasificacion)
                .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        }

        public override async Task<List<Cliente>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(c => c.TipoDocumento)
                .Include(c => c.TipoPersona)
                .Include(c => c.Clasificacion)
                .ToListAsync(cancellationToken);
        }

        public override async Task<List<Cliente>> GetAllAsync(Expression<Func<Cliente, bool>> predicate, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(c => c.TipoDocumento)
                .Include(c => c.TipoPersona)
                .Include(c => c.Clasificacion)
                .Where(predicate)
                .ToListAsync(cancellationToken);
        }

        public async Task<Cliente?> GetByDocumentoAsync(Guid tipoDocumentoId, string numeroDocumento, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(c => c.TipoDocumento)
                .Include(c => c.TipoPersona)
                .Include(c => c.Clasificacion)
                .FirstOrDefaultAsync(c => c.TipoDocumentoId == tipoDocumentoId && c.NumeroDocumento == numeroDocumento, cancellationToken);
        }

        public async Task<bool> ExistsByDocumentoAsync(Guid tipoDocumentoId, string numeroDocumento, CancellationToken cancellationToken = default)
        {
            return await _dbSet.AnyAsync(c => c.TipoDocumentoId == tipoDocumentoId && c.NumeroDocumento == numeroDocumento, cancellationToken);
        }
    }
}
