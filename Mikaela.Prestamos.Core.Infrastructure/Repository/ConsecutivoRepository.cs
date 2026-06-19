using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class ConsecutivoRepository : BaseRepository<Consecutivo>, IConsecutivoRepository
    {
        public ConsecutivoRepository(PrestamosDbContext context) : base(context) { }

        public async Task<Consecutivo?> GetByCodigoAsync(Guid tenantId, string codigo, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Codigo == codigo, cancellationToken);
        }
    }
}
