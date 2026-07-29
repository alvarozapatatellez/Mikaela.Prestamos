using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class ContratoTemplateRepository : BaseRepository<ContratoTemplate>, IContratoTemplateRepository
    {
        private readonly ITenantContext _tenantContext;

        public ContratoTemplateRepository(PrestamosDbContext context, ITenantContext tenantContext) : base(context)
        {
            _tenantContext = tenantContext;
        }

        public async Task<ContratoTemplate?> GetActivaByTipoAsync(string tipoContrato, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId;
            return await _dbSet
                .Where(t => t.TenantId == tenantId && t.TipoContrato == tipoContrato && t.EstaActiva)
                .OrderBy(t => t.Orden)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<ContratoTemplate>> GetByTipoAsync(string tipoContrato, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId;
            return await _dbSet
                .Where(t => t.TenantId == tenantId && t.TipoContrato == tipoContrato)
                .OrderBy(t => t.Orden)
                .ToListAsync(cancellationToken);
        }
    }
}