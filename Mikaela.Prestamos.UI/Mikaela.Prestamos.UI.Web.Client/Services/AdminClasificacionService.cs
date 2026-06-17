using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class AdminClasificacionService : IAdminClasificacionService
    {
        private readonly IApiService _api;
        public AdminClasificacionService(IApiService api) => _api = api;

        public Task<List<ClasificacionDto>> GetAllAsync() => _api.GetListAsync<ClasificacionDto>("clasificaciones");
        public Task<ClasificacionDto?> GetByIdAsync(Guid id) => _api.GetAsync<ClasificacionDto>($"clasificaciones/{id}");
        public Task<ClasificacionDto?> CreateAsync(CreateClasificacionRequest request) => _api.PostAsync<ClasificacionDto>("clasificaciones", request);
        public Task<ClasificacionDto?> UpdateAsync(Guid id, UpdateClasificacionRequest request) => _api.PutAsync<ClasificacionDto>($"clasificaciones/{id}", request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"clasificaciones/{id}");
    }
}
