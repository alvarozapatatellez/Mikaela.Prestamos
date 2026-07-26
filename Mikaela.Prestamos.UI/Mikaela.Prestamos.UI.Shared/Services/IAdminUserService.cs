using Merakodesoft.Auth.Contracts.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IAdminUserService
    {
        Task<List<UserDto>> GetAllAsync();
        Task<List<UserDto>> GetByRoleNameAsync(string roleName);
        Task<UserDto?> GetByIdAsync(Guid id);
        Task<UserDto?> CreateAsync(CreateUserRequest request);
        Task<UserDto?> UpdateAsync(Guid id, UpdateUserRequest request);
        Task<bool> DeleteAsync(Guid id);
        Task<bool> AssignRolesAsync(Guid userId, List<Guid> roleIds);
        Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordRequest request);
    }
}
