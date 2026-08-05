using Microsoft.AspNetCore.SignalR;
using Mikaela.Prestamos.Api.Hubs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Api.Services
{
    public class SignalRVisitaEventoPublisher : IVisitaEventoPublisher
    {
        private readonly IHubContext<VisitaHub, IVisitaHubClient> _hub;

        public SignalRVisitaEventoPublisher(IHubContext<VisitaHub, IVisitaHubClient> hub)
        {
            _hub = hub;
        }

        public Task VisitaIniciadaAsync(Guid tenantId, VisitaActivaDto visita, CancellationToken cancellationToken = default)
            => _hub.Clients.Group(VisitaHub.GroupName(tenantId)).VisitaIniciada(visita);

        public Task VisitaFinalizadaAsync(Guid tenantId, VisitaFinalizadaDto visita, CancellationToken cancellationToken = default)
            => _hub.Clients.Group(VisitaHub.GroupName(tenantId)).VisitaFinalizada(visita);

        public Task AlertaGeocercaAsync(Guid tenantId, AlertaTorreDto alerta, CancellationToken cancellationToken = default)
            => _hub.Clients.Group(VisitaHub.GroupName(tenantId)).AlertaGeocerca(alerta);

        public Task AlertaVisitaProlongadaAsync(Guid tenantId, AlertaTorreDto alerta, CancellationToken cancellationToken = default)
            => _hub.Clients.Group(VisitaHub.GroupName(tenantId)).AlertaVisitaProlongada(alerta);
    }
}
