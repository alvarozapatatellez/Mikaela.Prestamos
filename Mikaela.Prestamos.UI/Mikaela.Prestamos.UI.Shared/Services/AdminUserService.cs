using Merakodesoft.Auth.Contracts.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class AdminUserService : IAdminUserService
    {
        private readonly IApiService _api;
        public AdminUserService(IApiService api) => _api = api;

        public Task<List<UserDto>> GetAllAsync() => _api.GetListAsync<UserDto>("usuarios");
        public Task<List<UserDto>> GetByRoleNameAsync(string roleName) => _api.GetListAsync<UserDto>($"usuarios/by-role?roleName={Uri.EscapeDataString(roleName)}");
        public Task<UserDto?> GetByIdAsync(Guid id) => _api.GetAsync<UserDto>($"usuarios/{id}");
        public Task<UserDto?> CreateAsync(CreateUserRequest request) => _api.PostAsync<UserDto>("usuarios", request);
        public Task<UserDto?> UpdateAsync(Guid id, UpdateUserRequest request) => _api.PutAsync<UserDto>($"usuarios/{id}", request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"usuarios/{id}");

        public async Task<bool> AssignRolesAsync(Guid userId, List<Guid> roleIds)
        {
            await _api.PostAsync<object>($"usuarios/{userId}/roles", new { roleIds });
            return true;
        }

        public async Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
        {
            await _api.PostAsync<object>($"usuarios/{userId}/change-password", request);
            return true;
        }
    }
}
