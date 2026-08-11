using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class GestorCobranzaRepository : BaseRepository<GestorCobranza>, IGestorCobranzaRepository
    {
        public GestorCobranzaRepository(PrestamosDbContext context) : base(context)
        {
        }

        public async Task<GestorCobranza?> GetByAuthUserIdAsync(string authUserId, CancellationToken cancellationToken = default)
        {
            return await _dbSet.FirstOrDefaultAsync(g => g.AuthUserId == authUserId, cancellationToken);
        }

        public async Task<Dictionary<string, string>> GetNombresByAuthUserIdsAsync(List<string> authUserIds, CancellationToken cancellationToken = default)
        {
            if (authUserIds is null || authUserIds.Count == 0)
                return new Dictionary<string, string>();

            var distinctIds = authUserIds.Distinct().ToList();
            return await _dbSet
                .Where(g => distinctIds.Contains(g.AuthUserId))
                .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, cancellationToken);
        }
    }
}
