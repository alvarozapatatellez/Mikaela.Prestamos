using Merakodesoft.Auth.Contracts.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class AdminPermissionService : IAdminPermissionService
    {
        private readonly IApiService _api;
        public AdminPermissionService(IApiService api) => _api = api;

        public Task<List<PermissionDto>> GetAllAsync() => _api.GetListAsync<PermissionDto>("permisos");
    }
}
