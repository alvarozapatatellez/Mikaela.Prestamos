using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Core.Domain.Interfaces;

namespace Mikaela.Prestamos.Api.Controllers
{
    /// <summary>
    /// Proxy firmado de archivos: sirve los binarios (firmas, evidencias, fotos) desde Garage
    /// usando las credenciales del API. El bucket NO es de lectura pública, así que la web/MAUI
    /// nunca llaman a S3 directo; piden a este endpoint y el API descarga con sus keys.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ArchivosController : ControllerBase
    {
        private readonly IFileStorageService _fileStorage;
        private readonly ILogger<ArchivosController> _logger;

        public ArchivosController(IFileStorageService fileStorage, ILogger<ArchivosController> logger)
        {
            _fileStorage = fileStorage;
            _logger = logger;
        }

        /// <summary>GET /api/archivos?objectKey=registros_gestion/{id}/firma.png</summary>
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string objectKey, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(objectKey) || objectKey.Length > 512
                || objectKey.Contains("..") || objectKey.StartsWith('/') || objectKey.StartsWith('\\'))
            {
                return BadRequest(new { success = false, error = "objectKey inválido" });
            }

            var stream = await _fileStorage.DownloadAsync(objectKey, cancellationToken);
            if (stream is null)
                return NotFound(new { success = false, error = "Archivo no encontrado" });

            Response.Headers.CacheControl = "public, max-age=600";
            return File(stream, ObtenerContentType(objectKey));
        }

        private static string ObtenerContentType(string objectKey)
        {
            if (objectKey.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return "image/png";
            if (objectKey.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                || objectKey.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)) return "image/jpeg";
            if (objectKey.EndsWith(".webp", StringComparison.OrdinalIgnoreCase)) return "image/webp";
            if (objectKey.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) return "application/pdf";
            return "application/octet-stream";
        }
    }
}