using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class ActividadesService : IActividadesService
    {
        private readonly IApiService _api;
        public ActividadesService(IApiService api) => _api = api;

        public Task<List<TipoGestionDto>> GetAllAsync() => _api.GetListAsync<TipoGestionDto>("actividades");
        public Task<TipoGestionDto?> GetByIdAsync(Guid id) => _api.GetAsync<TipoGestionDto>($"actividades/{id}");
        public Task<TipoGestionDto?> CreateAsync(CreateTipoGestionRequest request) => _api.PostAsync<TipoGestionDto>("actividades", request);
        public Task<TipoGestionDto?> UpdateAsync(Guid id, UpdateTipoGestionRequest request) => _api.PutAsync<TipoGestionDto>($"actividades/{id}", request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"actividades/{id}");
    }
}
