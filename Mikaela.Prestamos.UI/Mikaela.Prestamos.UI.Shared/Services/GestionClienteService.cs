using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class GestionClienteService : IGestionClienteService
    {
        private readonly IApiService _api;
        public GestionClienteService(IApiService api) => _api = api;

        public Task<List<GestionClienteDto>> GetAllAsync() => _api.GetListAsync<GestionClienteDto>("gestionescliente");
        public Task<GestionClienteDto?> GetByIdAsync(Guid id) => _api.GetAsync<GestionClienteDto>($"gestionescliente/{id}");
        public Task<List<GestionClienteDto>> GetByGestorAsync(string gestorId) => _api.GetListAsync<GestionClienteDto>($"gestionescliente/gestor/{Uri.EscapeDataString(gestorId)}");
        public Task<GestionClienteDto?> CreateAsync(CreateGestionClienteRequest request) => _api.PostAsync<GestionClienteDto>("gestionescliente", request);
    }
}
