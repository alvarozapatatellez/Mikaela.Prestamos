using System.Net.Http.Json;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly HttpClient _http;

        public AdminDashboardService(HttpClient http)
        {
            _http = http;
        }

        public async Task<DashboardDto?> GetDashboardAsync()
        {
            return await _http.GetFromJsonAsync<DashboardDto>("api/proxy/dashboard");
        }
    }
}
