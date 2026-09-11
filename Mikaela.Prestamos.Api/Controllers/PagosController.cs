using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Api.Services;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Services;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class PagosController : ControllerBase
    {
        private readonly IPagoService _pagoService;
        private readonly ICurrentUserService _currentUser;

        public PagosController(IPagoService pagoService, ICurrentUserService currentUser)
        {
            _pagoService = pagoService;
            _currentUser = currentUser;
        }

        [Authorize(Policy = Permissions.Pagos_Read)]
        [HttpGet("prestamo/{prestamoId:guid}")]
        public async Task<IActionResult> GetByPrestamo(Guid prestamoId, CancellationToken cancellationToken)
        {
            var pagos = await _pagoService.GetByPrestamoAsync(prestamoId, cancellationToken);
            return Ok(ApiResponse<List<PagoDto>>.Ok(pagos));
        }

        [Authorize(Policy = Permissions.Pagos_Read)]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var pago = await _pagoService.GetByIdAsync(id, cancellationToken);
            if (pago is null)
                return NotFound(ApiResponse.Failure("Pago no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<PagoDto>.Ok(pago));
        }

        [Authorize(Policy = Permissions.Pagos_Register)]
        [HttpPost("registrar")]
        public async Task<IActionResult> Registrar([FromBody] CreatePagoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var resultado = await _pagoService.RegistrarPagoAsync(request, _currentUser.Email ?? _currentUser.UserId, cancellationToken);
                return Ok(ApiResponse<PagoResultDto>.Ok(resultado, "Pago registrado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Pagos_Read)]
        [HttpGet("{id:guid}/recibo")]
        public async Task<IActionResult> GetRecibo(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var recibo = await _pagoService.GenerarReciboHtmlAsync(id, cancellationToken);
                return Ok(ApiResponse<ReciboPagoResultDto>.Ok(recibo));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Pagos_Manage)]
        [HttpPost("{id:guid}/anular")]
        public async Task<IActionResult> Anular(Guid id, [FromBody] AnularPagoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var resultado = await _pagoService.AnularPagoAsync(id, request, _currentUser.Email ?? _currentUser.UserId, cancellationToken);
                return Ok(ApiResponse<AnularPagoResultDto>.Ok(resultado, "Pago anulado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }
    }
}
