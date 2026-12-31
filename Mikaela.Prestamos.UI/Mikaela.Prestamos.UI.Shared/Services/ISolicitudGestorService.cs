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

        /// <summary>
        /// Motivo por el que el servidor rechazó la creación (null cuando se guardó
        /// offline por pura falta de conexión). Se muestra al gestor para que sepa
        /// qué corregir antes de sincronizar.
        /// </summary>
        public string? ErrorServidor { get; set; }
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

        /// <summary>
        /// Actualiza una solicitud local (pendiente de sincronizar) con los datos del
        /// formulario y la vuelve a encolar. Solo aplica en MAUI; la web devuelve false.
        /// </summary>
        Task<bool> ActualizarLocalAsync(Guid id, CreateSolicitudCreditoRequest request);

        /// <summary>Exporta las solicitudes locales a un archivo JSON y lo comparte (MAUI).</summary>
        Task<string> ExportarLocalesAsync();

        /// <summary>Importa solicitudes desde un archivo JSON. Devuelve la cantidad importadas.</summary>
        Task<int> ImportarLocalesAsync();
    }
}
