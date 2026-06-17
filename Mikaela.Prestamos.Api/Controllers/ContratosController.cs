using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Services;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ContratosController : ControllerBase
    {
        private readonly IContratoService _contratoService;

        public ContratosController(IContratoService contratoService)
        {
            _contratoService = contratoService;
        }

        [HttpGet("prestamo/{prestamoId:guid}")]
        public async Task<IActionResult> GetByPrestamo(Guid prestamoId, CancellationToken cancellationToken)
        {
            var contrato = await _contratoService.GetByPrestamoAsync(prestamoId, cancellationToken);
            if (contrato is null)
                return NotFound(ApiResponse.Failure("Contrato no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<ContratoDto>.Ok(contrato));
        }

        [HttpPost("{contratoId:guid}/firmas")]
        public async Task<IActionResult> AddFirma(Guid contratoId, [FromBody] AddFirmaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var firma = await _contratoService.AddFirmaAsync(contratoId, request, cancellationToken);
                return Ok(ApiResponse<FirmaDigitalDto>.Ok(firma, "Firma registrada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }
    }
}
