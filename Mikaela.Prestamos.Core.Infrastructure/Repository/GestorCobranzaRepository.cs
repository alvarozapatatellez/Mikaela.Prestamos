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
    }
}
