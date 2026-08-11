using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class CierreDiarioRepository : BaseRepository<CierreDiario>, ICierreDiarioRepository
    {
        public CierreDiarioRepository(PrestamosDbContext context) : base(context)
        {
        }

        public async Task<CierreDiario?> GetByGestorYFechaAsync(string gestorId, DateTime fecha, CancellationToken cancellationToken = default)
        {
            return await _dbSet.FirstOrDefaultAsync(c => c.GestorId == gestorId && c.FechaCierre == fecha, cancellationToken);
        }

        public async Task<List<CierreDiario>> GetByGestorRangoAsync(string gestorId, DateTime desde, DateTime hasta, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Where(c => c.GestorId == gestorId && c.FechaCierre >= desde && c.FechaCierre <= hasta)
                .OrderByDescending(c => c.FechaCierre)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<CierreDiario>> GetRangoAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Where(c => c.FechaCierre >= desde && c.FechaCierre <= hasta)
                .OrderBy(c => c.GestorId)
                .ThenBy(c => c.FechaCierre)
                .ToListAsync(cancellationToken);
        }
    }
}
