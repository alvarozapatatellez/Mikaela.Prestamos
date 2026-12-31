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
    public class PrestamosController : ControllerBase
    {
        private readonly IPrestamoService _prestamoService;
        private readonly ICurrentUserService _currentUser;

        public PrestamosController(IPrestamoService prestamoService, ICurrentUserService currentUser)
        {
            _prestamoService = prestamoService;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Prestamos_Read)]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var prestamos = await _prestamoService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<List<PrestamoListDto>>.Ok(prestamos));
        }

        /// <summary>
        /// Listado paginado y filtrado (búsqueda por código/cliente/documento, estado,
        /// cliente o gestor). Es la variante que debe consumir la interfaz de listado;
        /// GetAll sin paginación se conserva para compatibilidad.
        /// </summary>
        [HttpGet("paged")]
        [Authorize(Policy = Permissions.Prestamos_Read)]
        public async Task<IActionResult> GetAllPaged(
            [FromQuery] string? buscar,
            [FromQuery] Guid? clienteId,
            [FromQuery] Guid? estadoId,
            [FromQuery] Guid? gestorId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var filtros = new PrestamoFiltrosDto
            {
                Buscar = buscar,
                ClienteId = clienteId,
                EstadoId = estadoId,
                GestorId = gestorId,
                Pagina = page,
                TamanoPagina = pageSize,
            };

            var resultado = await _prestamoService.GetAllPagedAsync(filtros, cancellationToken);
            return Ok(ApiResponse<PrestamoListPagedDto>.Ok(resultado));
        }

        [HttpGet("{id:guid}")]
        [Authorize(Policy = Permissions.Prestamos_Read)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var prestamo = await _prestamoService.GetByIdAsync(id, cancellationToken);
            if (prestamo is null)
                return NotFound(ApiResponse.Failure("Préstamo no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<PrestamoDetalleDto>.Ok(prestamo));
        }

        [HttpGet("cliente/{clienteId:guid}")]
        [Authorize(Policy = Permissions.Prestamos_Read)]
        public async Task<IActionResult> GetByCliente(Guid clienteId, CancellationToken cancellationToken)
        {
            var prestamos = await _prestamoService.GetByClienteAsync(clienteId, cancellationToken);
            return Ok(ApiResponse<List<PrestamoListDto>>.Ok(prestamos));
        }

        [HttpPost("{id:guid}/assign")]
        [Authorize(Policy = Permissions.Prestamos_Assign)]
        public async Task<IActionResult> AssignGestor(Guid id, [FromBody] AssignGestorRequest request, CancellationToken cancellationToken)
        {
            var prestamo = await _prestamoService.AssignGestorAsync(id, request.GestorId, cancellationToken);
            if (prestamo is null)
                return NotFound(ApiResponse.Failure("Préstamo no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<bool>.Ok(true, "Gestor asignado exitosamente"));
        }

        [HttpPost("{id:guid}/cancel")]
        [Authorize(Policy = Permissions.Prestamos_Update)]
        public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var cancelled = await _prestamoService.CancelAsync(id, cancellationToken);
                if (!cancelled)
                    return NotFound(ApiResponse.Failure("Préstamo no encontrado", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<bool>.Ok(true, "Préstamo cancelado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPost("{id:guid}/refinanciar")]
        [Authorize(Policy = Permissions.Prestamos_Update)]
        public async Task<IActionResult> Refinanciar(Guid id, [FromBody] CrearRefinanciacionRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var solicitud = await _prestamoService.RefinanciarAsync(id, request, _currentUser.UserId, cancellationToken);
                if (solicitud is null)
                    return NotFound(ApiResponse.Failure("Préstamo no encontrado", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<SolicitudCreditoDto>.Ok(solicitud, "Solicitud de refinanciación creada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        /// <summary>Genera (o regenera) el contrato del préstamo con la plantilla activa.</summary>
        /// <summary>
        /// Regenera los contratos de todos los préstamos con los parámetros vigentes:
        /// actualiza el HTML de los existentes y crea los que no tienen contrato.
        /// </summary>
        [HttpPost("regenerar-contratos")]
        [Authorize(Policy = Permissions.Prestamos_Update)]
        public async Task<IActionResult> RegenerarContratos(CancellationToken cancellationToken)
        {
            try
            {
                var (actualizados, creados) = await _prestamoService.RegenerarContratosMasivoAsync(cancellationToken);
                return Ok(ApiResponse<object>.Ok(new { actualizados, creados },
                    $"Contratos regenerados: {actualizados} actualizado(s), {creados} creado(s)"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPost("{id:guid}/generar-contrato")]
        [Authorize(Policy = Permissions.Prestamos_Update)]
        public async Task<IActionResult> GenerarContrato(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var prestamo = await _prestamoService.GenerarContratoAsync(id, cancellationToken);
                if (prestamo is null)
                    return NotFound(ApiResponse.Failure("Préstamo no encontrado", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<PrestamoDetalleDto>.Ok(prestamo, "Contrato generado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPost("{id:guid}/recalcular-plan")]
        [Authorize(Policy = Permissions.Prestamos_Update)]
        public async Task<IActionResult> RecalcularPlan(Guid id, [FromBody] RecalcularPlanRequest? request, CancellationToken cancellationToken)
        {
            try
            {
                var prestamo = await _prestamoService.RecalcularPlanPagoAsync(id, request?.DiasExcluidos, request is not null && request.LimpiarDiasPropios, cancellationToken);
                if (prestamo is null)
                    return NotFound(ApiResponse.Failure("Préstamo no encontrado", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<PrestamoDetalleDto>.Ok(prestamo, "Plan de pago recalculado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }
    }
}
