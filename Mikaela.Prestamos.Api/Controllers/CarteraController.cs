using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class CarteraController : ControllerBase
    {
        private readonly ICarteraImportService _importService;
        private readonly IGestorDirectorio _gestorDirectorio;
        private readonly ILogger<CarteraController> _logger;

        public CarteraController(
            ICarteraImportService importService,
            IGestorDirectorio gestorDirectorio,
            ILogger<CarteraController> logger)
        {
            _importService = importService;
            _gestorDirectorio = gestorDirectorio;
            _logger = logger;
        }

        /// <summary>
        /// Gestores disponibles para la carga: ya existen y están vinculados a un usuario
        /// de Auth activo. Se muestran al usuario para que escriba el código correcto.
        /// </summary>
        [HttpGet("gestores")]
        [Authorize(Policy = Permissions.Cartera_Import)]
        public async Task<IActionResult> Gestores(CancellationToken cancellationToken)
        {
            try
            {
                var gestores = await _gestorDirectorio.ObtenerDisponiblesAsync(cancellationToken);
                return Ok(ApiResponse<List<CarteraGestorDisponibleDto>>.Ok(gestores.ToList()));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los gestores disponibles para la carga de cartera");
                return StatusCode(500, ApiResponse.Failure(MensajeError(ex, "Error interno al obtener los gestores disponibles."), HttpContext.TraceIdentifier));
            }
        }

        [HttpPost("validar")]
        [Authorize(Policy = Permissions.Cartera_Import)]
        [RequestSizeLimit(50 * 1024 * 1024)]
        public async Task<IActionResult> Validar([FromForm] IFormFile archivo, CancellationToken cancellationToken)
        {
            var archivoBytes = await LeerArchivoAsync(archivo, cancellationToken);
            if (archivoBytes is null)
                return BadRequest(ApiResponse.Failure("Debe adjuntar un archivo .xlsx", HttpContext.TraceIdentifier));

            try
            {
                var resultado = await _importService.ValidarAsync(archivoBytes, cancellationToken);
                return Ok(ApiResponse<CarteraImportResultDto>.Ok(resultado, "Validación de cartera completada"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error no controlado al validar la carga de cartera");
                return StatusCode(500, ApiResponse.Failure(MensajeError(ex, "Error interno al validar la carga de cartera."), HttpContext.TraceIdentifier));
            }
        }

        [HttpPost("importar")]
        [Authorize(Policy = Permissions.Cartera_Import)]
        [RequestSizeLimit(50 * 1024 * 1024)]
        public async Task<IActionResult> Importar([FromForm] IFormFile archivo, CancellationToken cancellationToken)
        {
            var archivoBytes = await LeerArchivoAsync(archivo, cancellationToken);
            if (archivoBytes is null)
                return BadRequest(ApiResponse.Failure("Debe adjuntar un archivo .xlsx", HttpContext.TraceIdentifier));

            try
            {
                var resultado = await _importService.ImportarAsync(archivoBytes, cancellationToken);
                return Ok(ApiResponse<CarteraImportResultDto>.Ok(resultado, "Carga de cartera procesada"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error no controlado al procesar la carga de cartera");
                return StatusCode(500, ApiResponse.Failure(MensajeError(ex, "Error interno al procesar la carga de cartera."), HttpContext.TraceIdentifier));
            }
        }

        private static string MensajeError(Exception ex, string mensajeGenerico)
        {
            var environment = (Environment.GetEnvironmentVariable("ENVIRONMENT") ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"))?.ToLowerInvariant();
            return string.Equals(environment, "production", StringComparison.OrdinalIgnoreCase)
                ? mensajeGenerico
                : $"{mensajeGenerico} {ex.Message} {ex.InnerException?.Message}".Trim();
        }

        private async Task<byte[]?> LeerArchivoAsync(IFormFile? archivo, CancellationToken cancellationToken)
        {
            if (archivo is null || archivo.Length == 0)
                return null;

            if (!archivo.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                return null;

            using var ms = new MemoryStream();
            await archivo.CopyToAsync(ms, cancellationToken);
            return ms.ToArray();
        }
    }
}
