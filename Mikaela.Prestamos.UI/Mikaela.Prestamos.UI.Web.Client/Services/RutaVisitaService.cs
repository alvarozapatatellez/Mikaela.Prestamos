using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class RutaVisitaService : IRutaVisitaService
    {
        private readonly IApiService _api;
        public RutaVisitaService(IApiService api) => _api = api;

        public Task<List<RutaVisitaDto>> GetAllAsync(DateOnly? fecha = null)
        {
            var date = fecha ?? DateOnly.FromDateTime(DateTime.Today);
            return _api.GetListAsync<RutaVisitaDto>($"rutasvisita/fecha/{date:yyyy-MM-dd}");
        }

        public Task<List<RutaVisitaDto>> GetByGestorAsync(string gestorId) => _api.GetListAsync<RutaVisitaDto>($"rutasvisita/gestor/{gestorId}");
        public Task<List<RutaVisitaDto>> GetByFechaAsync(DateOnly fecha) => _api.GetListAsync<RutaVisitaDto>($"rutasvisita/fecha/{fecha:yyyy-MM-dd}");
        public Task<RutaVisitaDto?> GetByIdAsync(Guid id) => _api.GetAsync<RutaVisitaDto>($"rutasvisita/{id}");
        public Task<RutaVisitaDto?> CreateAsync(CreateRutaVisitaRequest request) => _api.PostAsync<RutaVisitaDto>("rutasvisita", request);
        public Task<bool> IniciarRutaAsync(Guid id) => _api.PostAsync<bool>($"rutasvisita/{id}/iniciar", new { });
        public Task<bool> CompletarRutaAsync(Guid id) => _api.PostAsync<bool>($"rutasvisita/{id}/completar", new { });
        public Task<bool> CancelarRutaAsync(Guid id) => _api.PostAsync<bool>($"rutasvisita/{id}/cancelar", new { });
        public Task<bool> IniciarVisitaAsync(Guid agendaId, IniciarVisitaRequest request) => _api.PostAsync<bool>($"rutasvisita/visitas/{agendaId}/iniciar", request);
        public Task<bool> CompletarVisitaAsync(Guid agendaId, CompletarVisitaRequest request) => _api.PostAsync<bool>($"rutasvisita/visitas/{agendaId}/completar", request);
        public Task<bool> ConfirmarVisitaAsync(Guid agendaId) => _api.PostAsync<bool>($"rutasvisita/visitas/{agendaId}/confirmar", new { });
    }
}