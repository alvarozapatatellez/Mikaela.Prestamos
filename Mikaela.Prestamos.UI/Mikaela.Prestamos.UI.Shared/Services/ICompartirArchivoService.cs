using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Genera un ticket del recibo (imagen PNG o PDF) y lo comparte por la hoja nativa de Android
    /// (WhatsApp, correo, Bluetooth, etc.). Solo disponible en la app MAUI/Android; en web es NoOp.
    /// </summary>
    public interface ICompartirArchivoService
    {
        /// <summary>Genera el ticket como imagen PNG y abre la hoja nativa de compartir.</summary>
        Task<bool> CompartirImagenAsync(ReciboImpresionDto recibo);

        /// <summary>Genera el ticket como PDF y abre la hoja nativa de compartir.</summary>
        Task<bool> CompartirPdfAsync(ReciboImpresionDto recibo);

        /// <summary>Comparte el recibo como texto plano por la hoja nativa.</summary>
        Task<bool> CompartirTextoAsync(ReciboImpresionDto recibo);

        /// <summary>Verifica o solicita el permiso necesario para guardar/compartir el ticket.</summary>
        Task<bool> VerificarOSolicitarPermisoAsync();
    }
}
