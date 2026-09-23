using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Genera un ticket del recibo (imagen PNG o PDF) y lo comparte por la hoja nativa
    /// de Android (WhatsApp, correo, Bluetooth, etc.) o por la Web Share API del navegador
    /// móvil en la versión web. El texto también se puede compartir, pero la UI del recibo
    /// solo ofrece imagen y PDF.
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
