using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly IApiService _api;

        public AdminDashboardService(IApiService api) => _api = api;

        public Task<DashboardDto?> GetDashboardAsync() => _api.GetAsync<DashboardDto>("dashboard");

        public Task<IndicadoresPorGestorDto?> GetIndicadoresPorGestorAsync(DateOnly? desde, DateOnly? hasta)
        {
            var query = new List<string>();
            if (desde.HasValue) query.Add($"desde={desde.Value:yyyy-MM-dd}");
            if (hasta.HasValue) query.Add($"hasta={hasta.Value:yyyy-MM-dd}");
            var qs = query.Count > 0 ? "?" + string.Join("&", query) : "";
            return _api.GetAsync<IndicadoresPorGestorDto>($"dashboard/indicadores{qs}");
        }
    }
}
