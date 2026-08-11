using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>No-op para proyectos web: el dashboard del gestor vive en la app móvil.</summary>
    public class NoOpGestorDashboardService : IGestorDashboardService
    {
        public Task<GestorDashboardDto> GetDashboardAsync(CancellationToken ct = default)
            => Task.FromResult(new GestorDashboardDto { EsGestor = false });
    }
}
