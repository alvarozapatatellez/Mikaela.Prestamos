using Merakodesoft.Auth.Contracts.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IAdminTenantService
    {
        Task<TenantDto?> GetByIdAsync(Guid id);
        Task<TenantDto?> UpdateAsync(Guid id, UpdateTenantRequest request);
    }
}
