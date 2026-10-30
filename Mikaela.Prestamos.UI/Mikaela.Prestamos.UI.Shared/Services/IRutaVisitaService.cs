using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IRutaVisitaService
    {
        Task<List<RutaVisitaDto>> GetAllAsync(DateOnly? fecha = null);
        Task<List<RutaVisitaDto>> GetByGestorAsync(string gestorId);
        Task<List<RutaVisitaDto>> GetByFechaAsync(DateOnly fecha);
        Task<RutaVisitaDto?> GetByIdAsync(Guid id);
        Task<RutaVisitaDto?> CreateAsync(CreateRutaVisitaRequest request);
        Task<bool> IniciarRutaAsync(Guid id);
        Task<bool> CompletarRutaAsync(Guid id);
        Task<bool> CancelarRutaAsync(Guid id);
        Task<AgendaGestionDto?> IniciarVisitaAsync(Guid agendaId, IniciarVisitaRequest request);
        Task<AgendaGestionDto?> CompletarVisitaAsync(Guid agendaId, CompletarVisitaRequest request);
        Task<AgendaGestionDto?> RegistrarActividadAsync(Guid agendaId, RegistrarActividadVisitaRequest request);
        Task<AgendaGestionDto?> RegistrarGeorreferenciaAsync(Guid agendaId, GeorreferenciaVisitaRequest request);
        Task<AgendaGestionDto?> MaterializarDesembolsoAsync(Guid agendaId, DesembolsoVisitaRequest request);
        Task<AgendaGestionDto?> CrearSolicitudCreditoAsync(Guid agendaId, SolicitudCreditoVisitaRequest request);
        Task<bool> ConfirmarVisitaAsync(Guid agendaId);
        Task<PagoResultDto?> RegistrarPagoVisitaAsync(Guid agendaId, CreatePagoRequest request);
        Task<ReciboPagoResultDto?> GetReciboDeVisitaAsync(Guid agendaId, Guid pagoId);
        Task<List<RutaCobroSugeridaDto>> ObtenerPendientesCobroAsync(DateOnly fecha);
        Task<List<RutaVisitaDto>?> GenerarRutasCobroAsync(DateOnly fecha);
        Task<PrestamoDetalleDto?> GetPrestamoDeVisitaAsync(Guid agendaId);

        /// <summary>
        /// Historico de pagos del gestor actual, servidor solamente. Filtros opcionales por
        /// cliente y por fecha de corte (pagos con FechaPago <= corte) aplicados en el API.
        /// </summary>
        Task<List<PagoHistorialDto>> GetPagosRealizadosAsync(Guid? clienteId = null, DateTime? corte = null);
    }
}