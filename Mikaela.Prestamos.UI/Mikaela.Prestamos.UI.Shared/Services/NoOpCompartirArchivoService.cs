using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>No-op para proyectos web: el compartir nativo por archivo vive en la app móvil (Android).</summary>
    public class NoOpCompartirArchivoService : ICompartirArchivoService
    {
        public Task<bool> CompartirImagenAsync(ReciboImpresionDto recibo) => Task.FromResult(false);

        public Task<bool> CompartirPdfAsync(ReciboImpresionDto recibo) => Task.FromResult(false);

        public Task<bool> CompartirTextoAsync(ReciboImpresionDto recibo) => Task.FromResult(false);

        public Task<bool> VerificarOSolicitarPermisoAsync() => Task.FromResult(true);
    }
}
