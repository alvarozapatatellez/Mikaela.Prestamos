using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface INotificacionService
    {
        Task<NotificacionesResumenDto> ObtenerResumenAsync(int limite, CancellationToken cancellationToken = default);
        Task<int> ContarNoLeidasAsync(CancellationToken cancellationToken = default);
        Task<int> GenerarNotificacionesMoraAsync(CancellationToken cancellationToken = default);
        Task CrearAsync(Guid tenantId, string authUserId, string tipo, string titulo, string mensaje, string? entidadId, CancellationToken cancellationToken = default);
        Task MarcarComoLeidaAsync(Guid id, CancellationToken cancellationToken = default);
        Task MarcarTodasComoLeidasAsync(CancellationToken cancellationToken = default);
    }
}
