using Merakodesoft.Auth.Contracts.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class AdminRoleService : IAdminRoleService
    {
        private readonly IApiService _api;
        public AdminRoleService(IApiService api) => _api = api;

        public Task<List<RoleDto>> GetAllAsync() => _api.GetListAsync<RoleDto>("roles");
        public Task<RoleDto?> GetByIdAsync(Guid id) => _api.GetAsync<RoleDto>($"roles/{id}");
        public Task<RoleDto?> CreateAsync(CreateRoleRequest request) => _api.PostAsync<RoleDto>("roles", request);
        public Task<RoleDto?> UpdateAsync(Guid id, UpdateRoleRequest request) => _api.PutAsync<RoleDto>($"roles/{id}", request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"roles/{id}");

        public async Task<bool> AssignPermissionsAsync(Guid roleId, List<Guid> permissionIds)
        {
            await _api.PostAsync<object>($"roles/{roleId}/permissions", new { permissionIds });
            return true;
        }
    }
}
