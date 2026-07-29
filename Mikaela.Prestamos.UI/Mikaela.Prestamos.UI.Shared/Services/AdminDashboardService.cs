using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly IApiService _api;

        public AdminDashboardService(IApiService api) => _api = api;

        public Task<DashboardDto?> GetDashboardAsync() => _api.GetAsync<DashboardDto>("dashboard");
    }
}
