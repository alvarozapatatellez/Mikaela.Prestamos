using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IConsecutivoRepository : IBaseRepository<Consecutivo>
    {
        Task<Consecutivo?> GetByCodigoAsync(Guid tenantId, string codigo, CancellationToken cancellationToken = default);
    }
}
