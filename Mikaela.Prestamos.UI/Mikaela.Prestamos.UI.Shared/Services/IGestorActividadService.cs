using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Registro de la trazabilidad de actividades del gestor. En MAUI persiste en SQLite
    /// (offline-first) y encola la sincronización; en web es un no-op.
    /// </summary>
    public interface IGestorActividadService
    {
        /// <summary>Registra la actividad localmente y la encola para sincronizar. Devuelve el Id local.</summary>
        Task<Guid> RegistrarAsync(RegistrarActividadGestorRequest request);

        /// <summary>Actividades del día actual (local, incluye pendientes de sincronizar).</summary>
        Task<List<ActividadGestorDto>> GetDelDiaAsync();

        /// <summary>
        /// Resumen contable de la jornada (cobros, gestiones, captaciones y desembolsos del día),
        /// calculado desde los datos locales del dispositivo con las mismas fuentes del cierre diario.
        /// </summary>
        Task<ResumenJornadaDto> GetResumenDelDiaAsync();
    }
}
