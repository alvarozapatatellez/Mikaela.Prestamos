using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IReglaNegocioClasificacionRepository : IBaseRepository<ReglaNegocioClasificacion>
    {
        Task<ReglaNegocioClasificacion?> GetByClasificacionCategoriaClaveAsync(
            Guid tenantId,
            Guid clasificacionId,
            string categoria,
            string clave,
            CancellationToken cancellationToken = default);
    }
}
