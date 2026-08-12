using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IAdminDashboardService
    {
        Task<DashboardDto?> GetDashboardAsync();
        Task<IndicadoresPorGestorDto?> GetIndicadoresPorGestorAsync(DateOnly? desde, DateOnly? hasta);
    }
}
