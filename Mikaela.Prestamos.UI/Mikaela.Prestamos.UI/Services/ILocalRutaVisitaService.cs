using Mikaela.Prestamos.UI.Data.Entities;

namespace Mikaela.Prestamos.UI.Services
{
    public interface ILocalRutaVisitaService
    {
        Task<List<RutaLocal>> GetRutasByGestorAsync(string gestorId, CancellationToken ct = default);
        Task<RutaLocal?> GetRutaByIdAsync(Guid id, CancellationToken ct = default);
        Task<RutaLocal?> GetRutaByServerIdAsync(Guid serverId, CancellationToken ct = default);
        Task GuardarRutaAsync(RutaLocal ruta, CancellationToken ct = default);
        Task GuardarRutaDesdeDtoAsync(Mikaela.Prestamos.UI.Shared.Models.DTOs.RutaVisitaDto dto, CancellationToken ct = default);
        Task IniciarRutaAsync(Guid rutaLocalId, CancellationToken ct = default);
        Task CompletarRutaAsync(Guid rutaLocalId, CancellationToken ct = default);
        Task CancelarRutaAsync(Guid rutaLocalId, CancellationToken ct = default);

        Task<VisitaLocal?> GetVisitaByIdAsync(Guid id, CancellationToken ct = default);
        Task IniciarVisitaAsync(Guid visitaLocalId, GeoPosition? position, CancellationToken ct = default);
        Task CompletarVisitaAsync(Guid visitaLocalId, CompletarVisitaLocalData data, CancellationToken ct = default);
        // Nota: cancelar visitas no es una acción del gestor (el resultado de no atender
        // se registra en la visita). Cancelar es una decisión administrativa de la web.

        Task GuardarPagoAsync(Guid visitaLocalId, PagoLocal pago, CancellationToken ct = default);
        Task GuardarPagoSincronizadoAsync(Guid visitaLocalId, Mikaela.Prestamos.UI.Shared.Models.DTOs.PagoDto pago, CancellationToken ct = default);
        Task<PagoLocal?> GetPagoByIdAsync(Guid id, CancellationToken ct = default);
        Task GuardarPagoDtoAsync(Mikaela.Prestamos.UI.Shared.Models.DTOs.PagoDto pago, CancellationToken ct = default);
        Task<List<VisitaLocal>> GetVisitasPendientesSyncAsync(CancellationToken ct = default);
        Task<List<PagoLocal>> GetPagosPendientesSyncAsync(CancellationToken ct = default);
        Task MarcarSincronizadoAsync<T>(T entity, CancellationToken ct = default) where T : class, ILocalEntity;

        Task<VisitaLocal?> GetVisitaByServerIdAsync(Guid serverVisitaId, CancellationToken ct = default);
        Task GuardarPrestamoAsync(PrestamoLocal prestamo, CancellationToken ct = default);
        Task<PrestamoLocal?> GetPrestamoByServerIdAsync(Guid serverPrestamoId, CancellationToken ct = default);
        Task<PrestamoLocal?> MarcarCuotaPagadaOfflineAsync(Guid prestamoServerId, CancellationToken ct = default);
        Task LimpiarJornadasAnterioresAsync(CancellationToken ct = default);
    }

    public class CompletarVisitaLocalData
    {
        public GeoPosition? PosicionFin { get; set; }
        public string? Notas { get; set; }
        public string? Resultado { get; set; }
        public string? PersonaContacto { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? EvidenciaFotografica { get; set; }
        public List<Guid> ActividadIds { get; set; } = new();
    }

    public interface ILocalEntity
    {
        bool IsSynced { get; set; }
        DateTime UpdatedAt { get; set; }
    }
}
