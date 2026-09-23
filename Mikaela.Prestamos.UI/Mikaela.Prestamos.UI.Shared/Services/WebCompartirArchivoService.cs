using Microsoft.JSInterop;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Comparte el recibo como archivo imagen (PNG) o PDF desde la web usando la
    /// Web Share API (<c>navigator.share</c> con archivos) de los navegadores móviles.
    /// La imagen se dibuja en un <c>&lt;canvas&gt;</c> y el PDF se construye a mano en
    /// app.js, sin librerías externas, replicando el mismo diseño del ticket.
    /// </summary>
    public class WebCompartirArchivoService : ICompartirArchivoService
    {
        private readonly IJSRuntime _js;

        public WebCompartirArchivoService(IJSRuntime js) => _js = js;

        public Task<bool> CompartirImagenAsync(ReciboImpresionDto recibo)
            => CompartirArchivoAsync("appInterop.shareTicketAsImage", recibo, "png");

        public Task<bool> CompartirPdfAsync(ReciboImpresionDto recibo)
            => CompartirArchivoAsync("appInterop.shareTicketAsPdf", recibo, "pdf");

        public async Task<bool> CompartirTextoAsync(ReciboImpresionDto recibo)
        {
            try
            {
                var texto = string.Join("\n", ReciboTicketLayout.Compilar(recibo).Select(l => l.Texto));
                var titulo = recibo.Titulo ?? "Recibo de pago";
                var resultado = await _js.InvokeAsync<string>("appInterop.shareTicketText", titulo, texto);
                return EsExitoso(resultado);
            }
            catch
            {
                // Compartir es opcional: nunca debe tumbar la UI del recibo.
                return false;
            }
        }

        public Task<bool> VerificarOSolicitarPermisoAsync()
            // En web la Web Share API no requiere permisos previos.
            => Task.FromResult(true);

        private async Task<bool> CompartirArchivoAsync(string funcion, ReciboImpresionDto recibo, string extension)
        {
            try
            {
                var lineas = ReciboTicketLayout.Compilar(recibo)
                    .Select(l => new
                    {
                        t = l.Texto,
                        s = l.EsSeparador,
                        b = l.EsBlanco,
                        c = l.Centrado,
                        n = l.Negrita,
                        h = l.Destacado
                    });
                var json = System.Text.Json.JsonSerializer.Serialize(lineas);
                var titulo = recibo.Titulo ?? "Recibo de pago";
                var resultado = await _js.InvokeAsync<string>(funcion, json, NombreArchivo(recibo, extension), titulo);
                return EsExitoso(resultado);
            }
            catch
            {
                return false;
            }
        }

        private static bool EsExitoso(string resultado)
            => resultado is "ok" or "aborted"; // "aborted" = el usuario canceló la hoja de compartir, no es error.

        private static string NombreArchivo(ReciboImpresionDto recibo, string extension)
        {
            var numero = string.IsNullOrWhiteSpace(recibo.NumeroRecibo) ? "recibo" : recibo.NumeroRecibo.Trim();
            return $"recibo_{numero}.{extension}";
        }
    }
}