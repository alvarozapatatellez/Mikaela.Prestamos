using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IRutaVisitaRepository : IBaseRepository<RutaVisita>
    {
        Task<RutaVisita?> GetWithVisitasAsync(Guid id, bool conResumenPrestamo = false, CancellationToken cancellationToken = default);
        Task<RutaVisita?> GetByAgendaIdAsync(Guid agendaId, CancellationToken cancellationToken = default);
        Task<List<RutaVisita>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default);
        Task<List<RutaVisita>> GetByFechaAsync(DateOnly fecha, CancellationToken cancellationToken = default);
        Task<Dictionary<Guid, DateTime>> GetFechasVencimientoPendientesAsync(List<Guid> prestamoIds, CancellationToken cancellationToken = default);
    }
}
