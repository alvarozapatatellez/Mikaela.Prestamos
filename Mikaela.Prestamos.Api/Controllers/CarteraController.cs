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
        private readonly ILogger<CarteraController> _logger;

        public CarteraController(ICarteraImportService importService, ILogger<CarteraController> logger)
        {
            _importService = importService;
            _logger = logger;
        }

        [HttpPost("importar")]
        [Authorize(Policy = Permissions.Cartera_Import)]
        [RequestSizeLimit(50 * 1024 * 1024)]
        public async Task<IActionResult> Importar([FromForm] IFormFile archivo, CancellationToken cancellationToken)
        {
            if (archivo is null || archivo.Length == 0)
                return BadRequest(ApiResponse.Failure("Debe adjuntar un archivo .xlsx", HttpContext.TraceIdentifier));

            if (!archivo.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                return BadRequest(ApiResponse.Failure("El archivo debe tener extensión .xlsx", HttpContext.TraceIdentifier));

            using var ms = new MemoryStream();
            await archivo.CopyToAsync(ms, cancellationToken);
            var bytes = ms.ToArray();

            try
            {
                var resultado = await _importService.ImportarAsync(bytes, cancellationToken);
                return Ok(ApiResponse<CarteraImportResultDto>.Ok(resultado, "Carga de cartera procesada"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error no controlado al procesar la carga de cartera");
                return StatusCode(500, ApiResponse.Failure("Error interno al procesar la carga de cartera.", HttpContext.TraceIdentifier));
            }
        }
    }
}
