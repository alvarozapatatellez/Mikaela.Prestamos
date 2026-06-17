using Merakodesoft.Auth.Contracts.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class AdminTenantService : IAdminTenantService
    {
        private readonly IApiService _api;
        public AdminTenantService(IApiService api) => _api = api;

        public Task<TenantDto?> GetByIdAsync(Guid id) => _api.GetAsync<TenantDto>($"empresa/{id}");
        public Task<TenantDto?> UpdateAsync(Guid id, UpdateTenantRequest request) => _api.PutAsync<TenantDto>($"empresa/{id}", request);
    }
}
