using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface INotificacionService
    {
        Task<NotificacionesResumenDto?> ObtenerResumenAsync();
        Task<int> ContarNoLeidasAsync();
        Task<bool> MarcarComoLeidaAsync(Guid id);
        Task<bool> MarcarTodasComoLeidasAsync();
    }

    public class NotificacionService : INotificacionService
    {
        private readonly IApiService _api;

        public NotificacionService(IApiService api)
        {
            _api = api;
        }

        public Task<NotificacionesResumenDto?> ObtenerResumenAsync()
            => _api.GetAsync<NotificacionesResumenDto>("notificaciones");

        public async Task<int> ContarNoLeidasAsync()
            => await _api.GetAsync<int>("notificaciones/no-leidas");

        public async Task<bool> MarcarComoLeidaAsync(Guid id)
            => await _api.PostAsync<object>($"notificaciones/{id}/leida", new { }) is not null;

        public async Task<bool> MarcarTodasComoLeidasAsync()
            => await _api.PostAsync<object>("notificaciones/marcar-todas-leidas", new { }) is not null;
    }
}
