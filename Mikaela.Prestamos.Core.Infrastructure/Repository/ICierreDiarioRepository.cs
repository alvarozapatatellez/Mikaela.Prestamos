using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface ICierreDiarioRepository : IBaseRepository<CierreDiario>
    {
        Task<CierreDiario?> GetByGestorYFechaAsync(string gestorId, DateTime fecha, CancellationToken cancellationToken = default);
        Task<List<CierreDiario>> GetByGestorRangoAsync(string gestorId, DateTime desde, DateTime hasta, CancellationToken cancellationToken = default);
        Task<List<CierreDiario>> GetRangoAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default);
    }
}
