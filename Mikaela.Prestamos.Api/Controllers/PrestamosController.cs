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
    public class PrestamosController : ControllerBase
    {
        private readonly IPrestamoService _prestamoService;

        public PrestamosController(IPrestamoService prestamoService)
        {
            _prestamoService = prestamoService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var prestamos = await _prestamoService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<List<PrestamoListDto>>.Ok(prestamos));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var prestamo = await _prestamoService.GetByIdAsync(id, cancellationToken);
            if (prestamo is null)
                return NotFound(ApiResponse.Failure("Préstamo no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<PrestamoDetalleDto>.Ok(prestamo));
        }

        [HttpGet("cliente/{clienteId:guid}")]
        public async Task<IActionResult> GetByCliente(Guid clienteId, CancellationToken cancellationToken)
        {
            var prestamos = await _prestamoService.GetByClienteAsync(clienteId, cancellationToken);
            return Ok(ApiResponse<List<PrestamoListDto>>.Ok(prestamos));
        }
    }
}
