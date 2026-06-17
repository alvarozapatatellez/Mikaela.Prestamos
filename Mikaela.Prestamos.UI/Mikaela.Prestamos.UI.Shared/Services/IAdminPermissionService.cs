using Merakodesoft.Auth.Contracts.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IAdminPermissionService
    {
        Task<List<PermissionDto>> GetAllAsync();
    }
}
