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
    public class RutasVisitaController : ControllerBase
    {
        private readonly IRutaVisitaService _rutaService;
        private readonly ICurrentUserService _currentUser;

        public RutasVisitaController(IRutaVisitaService rutaService, ICurrentUserService currentUser)
        {
            _rutaService = rutaService;
            _currentUser = currentUser;
        }

        [Authorize(Policy = Permissions.Rutas_Read)]
        [HttpGet("gestor/{gestorId}")]
        public async Task<IActionResult> GetByGestor(string gestorId, CancellationToken cancellationToken)
        {
            var rutas = await _rutaService.GetByGestorAsync(gestorId, cancellationToken);
            return Ok(ApiResponse<List<RutaVisitaDto>>.Ok(rutas));
        }

        [Authorize(Policy = Permissions.Rutas_Read)]
        [HttpGet("fecha/{fecha}")]
        public async Task<IActionResult> GetByFecha(DateOnly fecha, CancellationToken cancellationToken)
        {
            var rutas = await _rutaService.GetByFechaAsync(fecha, cancellationToken);
            return Ok(ApiResponse<List<RutaVisitaDto>>.Ok(rutas));
        }

        [Authorize(Policy = Permissions.Rutas_Read)]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var ruta = await _rutaService.GetByIdAsync(id, cancellationToken);
            if (ruta is null)
                return NotFound(ApiResponse.Failure("Ruta no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<RutaVisitaDto>.Ok(ruta));
        }

        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateRutaVisitaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var ruta = await _rutaService.CreateAsync(request, _currentUser.UserId, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = ruta.Id },
                    ApiResponse<RutaVisitaDto>.Ok(ruta, "Ruta creada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost("{id:guid}/iniciar")]
        public async Task<IActionResult> IniciarRuta(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var iniciada = await _rutaService.IniciarRutaAsync(id, cancellationToken);
                if (!iniciada)
                    return NotFound(ApiResponse.Failure("Ruta no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Ruta iniciada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost("{id:guid}/completar")]
        public async Task<IActionResult> CompletarRuta(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var completada = await _rutaService.CompletarRutaAsync(id, cancellationToken);
                if (!completada)
                    return NotFound(ApiResponse.Failure("Ruta no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Ruta completada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost("{id:guid}/cancelar")]
        public async Task<IActionResult> CancelarRuta(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var cancelada = await _rutaService.CancelarRutaAsync(id, cancellationToken);
                if (!cancelada)
                    return NotFound(ApiResponse.Failure("Ruta no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Ruta cancelada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost("visitas/{agendaId:guid}/iniciar")]
        public async Task<IActionResult> IniciarVisita(Guid agendaId, [FromBody] IniciarVisitaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var agenda = await _rutaService.IniciarVisitaAsync(agendaId, request, cancellationToken);
                return Ok(ApiResponse<AgendaGestionDto>.Ok(agenda, "Visita iniciada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost("visitas/{agendaId:guid}/completar")]
        public async Task<IActionResult> CompletarVisita(Guid agendaId, [FromBody] CompletarVisitaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var agenda = await _rutaService.CompletarVisitaAsync(agendaId, request, cancellationToken);
                return Ok(ApiResponse<AgendaGestionDto>.Ok(agenda, "Visita completada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost("visitas/{agendaId:guid}/confirmar")]
        public async Task<IActionResult> ConfirmarVisita(Guid agendaId, CancellationToken cancellationToken)
        {
            try
            {
                var confirmada = await _rutaService.ConfirmarVisitaAsync(agendaId, cancellationToken);
                if (!confirmada)
                    return NotFound(ApiResponse.Failure("Visita no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Visita confirmada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }
    }
}
