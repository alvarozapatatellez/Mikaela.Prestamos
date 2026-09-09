using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IRutaVisitaRepository : IBaseRepository<RutaVisita>
    {
        Task<RutaVisita?> GetWithVisitasAsync(Guid id, CancellationToken cancellationToken = default);
        Task<RutaVisita?> GetByAgendaIdAsync(Guid agendaId, CancellationToken cancellationToken = default);
        Task<(string GestorId, Guid? PrestamoId)?> GetGestorYPrestamoPorAgendaAsync(Guid agendaId, CancellationToken cancellationToken = default);
        Task<List<RutaVisita>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default);
        Task<List<RutaVisita>> GetByFechaAsync(DateOnly fecha, CancellationToken cancellationToken = default);
    }
}
