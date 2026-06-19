using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class ReglaNegocioClasificacionRepository : BaseRepository<ReglaNegocioClasificacion>, IReglaNegocioClasificacionRepository
    {
        public ReglaNegocioClasificacionRepository(PrestamosDbContext context) : base(context) { }

        public async Task<ReglaNegocioClasificacion?> GetByClasificacionCategoriaClaveAsync(
            Guid tenantId,
            Guid clasificacionId,
            string categoria,
            string clave,
            CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.TenantId == tenantId &&
                    r.ClasificacionId == clasificacionId &&
                    r.Categoria == categoria &&
                    r.Clave == clave,
                    cancellationToken);
        }
    }
}
