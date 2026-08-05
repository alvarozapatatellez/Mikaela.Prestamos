using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Mikaela.Prestamos.Core.Application.DTOs;
using System.Security.Claims;

namespace Mikaela.Prestamos.Api.Hubs
{
    public interface IVisitaHubClient
    {
        Task VisitaIniciada(VisitaActivaDto visita);
        Task VisitaFinalizada(VisitaFinalizadaDto visita);
        Task AlertaGeocerca(AlertaTorreDto alerta);
        Task AlertaVisitaProlongada(AlertaTorreDto alerta);
    }

    [Authorize]
    public class VisitaHub : Hub<IVisitaHubClient>
    {
        public const string GroupPrefix = "tenant-";

        public static string GroupName(Guid tenantId) => $"{GroupPrefix}{tenantId}";

        public override async Task OnConnectedAsync()
        {
            var tenantId = Context.User?.FindFirstValue("tenant_id");
            if (Guid.TryParse(tenantId, out var parsed))
                await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(parsed));

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var tenantId = Context.User?.FindFirstValue("tenant_id");
            if (Guid.TryParse(tenantId, out var parsed))
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(parsed));

            await base.OnDisconnectedAsync(exception);
        }
    }
}
