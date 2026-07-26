using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class GestorCobranzaService : IGestorCobranzaService
    {
        private readonly IApiService _api;
        public GestorCobranzaService(IApiService api) => _api = api;

        public Task<List<GestorCobranzaDto>> GetAllAsync() => _api.GetListAsync<GestorCobranzaDto>("gestorescobranza");
        public Task<GestorCobranzaDto?> GetByIdAsync(Guid id) => _api.GetAsync<GestorCobranzaDto>($"gestorescobranza/{id}");
        public Task<GestorCobranzaDto?> CreateAsync(CreateGestorCobranzaRequest request) => _api.PostAsync<GestorCobranzaDto>("gestorescobranza", request);
        public Task<GestorCobranzaDto?> CreateWithUserAsync(CreateGestorWithUserRequest request) => _api.PostAsync<GestorCobranzaDto>("gestorescobranza/with-user", request);
        public Task<GestorCobranzaDto?> UpdateAsync(Guid id, UpdateGestorCobranzaRequest request) => _api.PutAsync<GestorCobranzaDto>($"gestorescobranza/{id}", request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"gestorescobranza/{id}");
    }
}