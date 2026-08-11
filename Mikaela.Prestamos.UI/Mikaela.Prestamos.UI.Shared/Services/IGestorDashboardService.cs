using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Resumen del día para el dashboard del gestor.
    /// En MAUI se alimenta de la BD local (offline); en web es un no-op.
    /// </summary>
    public interface IGestorDashboardService
    {
        Task<GestorDashboardDto> GetDashboardAsync(CancellationToken ct = default);
    }
}
