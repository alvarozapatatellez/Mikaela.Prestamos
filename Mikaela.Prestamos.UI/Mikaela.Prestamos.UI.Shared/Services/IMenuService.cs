using Merakodesoft.Auth.Contracts.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IMenuService
    {
        Task<List<NavigationModuleDto>> GetNavigationAsync();
        Task<List<NavigationProductGroupDto>> GetNavigationForAssignmentAsync(Guid? tenantId = null);
    }
}