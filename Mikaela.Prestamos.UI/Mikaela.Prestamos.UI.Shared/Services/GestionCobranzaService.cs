using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class GestionCobranzaService : IGestionCobranzaService
    {
        private readonly IApiService _api;
        public GestionCobranzaService(IApiService api) => _api = api;

        public Task<List<GestionCobranzaDto>> GetAllAsync() => _api.GetListAsync<GestionCobranzaDto>("gestionescobranza");
        public Task<GestionCobranzaDto?> GetByIdAsync(Guid id) => _api.GetAsync<GestionCobranzaDto>($"gestionescobranza/{id}");
        public Task<List<GestionCobranzaDto>> GetByGestorAsync(string gestorId) => _api.GetListAsync<GestionCobranzaDto>($"gestionescobranza/gestor/{Uri.EscapeDataString(gestorId)}");
        public Task<List<GestionCobranzaDto>> GetByPrestamoAsync(Guid prestamoId) => _api.GetListAsync<GestionCobranzaDto>($"gestionescobranza/prestamo/{prestamoId}");
        public Task<GestionCobranzaDto?> CreateAsync(CreateGestionCobranzaRequest request) => _api.PostAsync<GestionCobranzaDto>("gestionescobranza", request);
        public Task<bool> AsignarGestorAsync(Guid id, AsignarGestorRequest request) => _api.PostAsync<bool>($"gestionescobranza/{id}/asignar-gestor", request);
        public Task<List<RegistroGestionDto>> GetRegistrosAsync(Guid gestionId) => _api.GetListAsync<RegistroGestionDto>($"gestionescobranza/{gestionId}/registros");
        public Task<RegistroGestionDto?> CreateRegistroAsync(Guid gestionId, CreateRegistroGestionRequest request) => _api.PostAsync<RegistroGestionDto>($"gestionescobranza/{gestionId}/registros", request);
    }
}