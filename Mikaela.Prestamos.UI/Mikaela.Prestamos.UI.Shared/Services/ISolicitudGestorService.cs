using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>Resultado de crear una solicitud desde el dispositivo del gestor.</summary>
    public class SolicitudGestorResult
    {
        /// <summary>Id de la solicitud en el servidor (online) o Id local (offline).</summary>
        public Guid Id { get; set; }

        /// <summary>Código asignado (solo online).</summary>
        public string? CodigoSolicitud { get; set; }

        /// <summary>True si quedó pendiente de sincronizar en el dispositivo.</summary>
        public bool EsOffline { get; set; }
    }

    /// <summary>
    /// Creación de solicitudes de crédito desde el gestor. En MAUI crea directamente en el
    /// servidor si hay conexión y si no la guarda en SQLite y la encola; en web usa la API.
    /// </summary>
    public interface ISolicitudGestorService
    {
        Task<SolicitudGestorResult> CrearAsync(CreateSolicitudCreditoRequest request);
        Task<List<SolicitudCreditoLocalResumenDto>> ObtenerLocalesAsync();
        Task<SolicitudCreditoLocalDetalleDto?> ObtenerLocalPorIdAsync(Guid id);
    }
}
