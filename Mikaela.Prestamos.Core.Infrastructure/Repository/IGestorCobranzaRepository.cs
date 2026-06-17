using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IGestorCobranzaRepository : IBaseRepository<GestorCobranza>
    {
        Task<GestorCobranza?> GetByAuthUserIdAsync(string authUserId, CancellationToken cancellationToken = default);
    }
}
