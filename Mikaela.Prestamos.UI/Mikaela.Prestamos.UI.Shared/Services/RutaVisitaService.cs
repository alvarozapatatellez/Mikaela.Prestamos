using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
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
        public Task<AgendaGestionDto?> IniciarVisitaAsync(Guid agendaId, IniciarVisitaRequest request) => _api.PostAsync<AgendaGestionDto>($"rutasvisita/visitas/{agendaId}/iniciar", request);
        public Task<AgendaGestionDto?> CompletarVisitaAsync(Guid agendaId, CompletarVisitaRequest request) => _api.PostAsync<AgendaGestionDto>($"rutasvisita/visitas/{agendaId}/completar", request);
        public Task<AgendaGestionDto?> RegistrarActividadAsync(Guid agendaId, RegistrarActividadVisitaRequest request) => _api.PostAsync<AgendaGestionDto>($"rutasvisita/visitas/{agendaId}/registrar-actividad", request);
        public Task<AgendaGestionDto?> RegistrarGeorreferenciaAsync(Guid agendaId, GeorreferenciaVisitaRequest request) => _api.PostAsync<AgendaGestionDto>($"rutasvisita/visitas/{agendaId}/georreferencia", request);
        public Task<AgendaGestionDto?> MaterializarDesembolsoAsync(Guid agendaId, DesembolsoVisitaRequest request) => _api.PostAsync<AgendaGestionDto>($"rutasvisita/visitas/{agendaId}/desembolso", request);
        public Task<AgendaGestionDto?> CrearSolicitudCreditoAsync(Guid agendaId, SolicitudCreditoVisitaRequest request) => _api.PostAsync<AgendaGestionDto>($"rutasvisita/visitas/{agendaId}/solicitud-credito", request);
        public Task<bool> ConfirmarVisitaAsync(Guid agendaId) => _api.PostAsync<bool>($"rutasvisita/visitas/{agendaId}/confirmar", new { });
        public Task<PagoResultDto?> RegistrarPagoVisitaAsync(Guid agendaId, CreatePagoRequest request) => _api.PostAsync<PagoResultDto>($"rutasvisita/visitas/{agendaId}/registrar-pago", request);
        public Task<ReciboPagoResultDto?> GetReciboDeVisitaAsync(Guid agendaId, Guid pagoId) => _api.GetAsync<ReciboPagoResultDto>($"rutasvisita/visitas/{agendaId}/pagos/{pagoId}/recibo");
        public Task<List<RutaCobroSugeridaDto>> ObtenerPendientesCobroAsync(DateOnly fecha) => _api.GetListAsync<RutaCobroSugeridaDto>($"rutasvisita/pendientes-cobro?fecha={fecha:yyyy-MM-dd}");
        public Task<List<RutaVisitaDto>?> GenerarRutasCobroAsync(DateOnly fecha) => _api.PostAsync<List<RutaVisitaDto>>("rutasvisita/generar-cobro", new GenerarRutasCobroRequest { Fecha = fecha });
        public Task<PrestamoDetalleDto?> GetPrestamoDeVisitaAsync(Guid agendaId) => _api.GetAsync<PrestamoDetalleDto>($"rutasvisita/visitas/{agendaId}/prestamo");
        public Task<List<PagoHistorialDto>> GetPagosRealizadosAsync(Guid? clienteId = null, DateTime? desde = null, DateTime? hasta = null)
        {
            var parametros = new List<string>();
            if (clienteId.HasValue)
                parametros.Add($"clienteId={clienteId.Value}");
            if (desde.HasValue)
                parametros.Add($"desde={desde.Value:yyyy-MM-ddTHH:mm:ss}");
            if (hasta.HasValue)
                parametros.Add($"hasta={hasta.Value:yyyy-MM-ddTHH:mm:ss}");

            var url = "rutasvisita/pagos-realizados";
            if (parametros.Count > 0)
                url += "?" + string.Join("&", parametros);

            return _api.GetListAsync<PagoHistorialDto>(url);
        }
    }
}