using Merakodesoft.Auth.Contracts.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IAdminRoleService
    {
        Task<List<RoleDto>> GetAllAsync();
        Task<RoleDto?> GetByIdAsync(Guid id);
        Task<RoleDto?> CreateAsync(CreateRoleRequest request);
        Task<RoleDto?> UpdateAsync(Guid id, UpdateRoleRequest request);
        Task<bool> DeleteAsync(Guid id);
        Task<bool> AssignPermissionsAsync(Guid roleId, List<Guid> permissionIds);
    }
}
