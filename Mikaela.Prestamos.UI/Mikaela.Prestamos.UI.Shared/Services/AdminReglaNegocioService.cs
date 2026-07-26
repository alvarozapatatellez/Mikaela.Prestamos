using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class AdminReglaNegocioService : IAdminReglaNegocioService
    {
        private readonly IApiService _api;

        public AdminReglaNegocioService(IApiService api) => _api = api;

        public Task<List<ReglaNegocioClasificacionDto>> GetByCategoriaAsync(string categoria) =>
            _api.GetListAsync<ReglaNegocioClasificacionDto>($"ReglasNegocioClasificacion?categoria={categoria}");

        public Task<ReglaNegocioClasificacionDto?> GetByIdAsync(Guid id) =>
            _api.GetAsync<ReglaNegocioClasificacionDto>($"ReglasNegocioClasificacion/{id}");

        public Task<ReglaNegocioClasificacionDto?> CreateAsync(CreateReglaNegocioClasificacionRequest request) =>
            _api.PostAsync<ReglaNegocioClasificacionDto>("ReglasNegocioClasificacion", request);

        public Task<ReglaNegocioClasificacionDto?> UpdateAsync(Guid id, UpdateReglaNegocioClasificacionRequest request) =>
            _api.PutAsync<ReglaNegocioClasificacionDto>($"ReglasNegocioClasificacion/{id}", request);

        public Task<bool> DeleteAsync(Guid id) =>
            _api.DeleteAsync($"ReglasNegocioClasificacion/{id}");
    }
}
