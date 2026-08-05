using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface IVisitaEventoPublisher
    {
        Task VisitaIniciadaAsync(Guid tenantId, VisitaActivaDto visita, CancellationToken cancellationToken = default);
        Task VisitaFinalizadaAsync(Guid tenantId, VisitaFinalizadaDto visita, CancellationToken cancellationToken = default);
        Task AlertaGeocercaAsync(Guid tenantId, AlertaTorreDto alerta, CancellationToken cancellationToken = default);
        Task AlertaVisitaProlongadaAsync(Guid tenantId, AlertaTorreDto alerta, CancellationToken cancellationToken = default);
    }
}
