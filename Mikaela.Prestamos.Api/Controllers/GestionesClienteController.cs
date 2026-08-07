using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Services;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class GestionesClienteController : ControllerBase
    {
        private readonly IGestionClienteService _gestionService;

        public GestionesClienteController(IGestionClienteService gestionService)
        {
            _gestionService = gestionService;
        }

        [Authorize(Policy = Permissions.Cobranza_Read)]
        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var gestiones = await _gestionService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<List<GestionClienteDto>>.Ok(gestiones));
        }

        [Authorize(Policy = Permissions.Cobranza_Read)]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var gestion = await _gestionService.GetByIdAsync(id, cancellationToken);
            if (gestion is null)
                return NotFound(ApiResponse.Failure("Gestión no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<GestionClienteDto>.Ok(gestion));
        }

        [Authorize(Policy = Permissions.Cobranza_Read)]
        [HttpGet("cliente/{clienteId:guid}")]
        public async Task<IActionResult> GetByCliente(Guid clienteId, CancellationToken cancellationToken)
        {
            var gestiones = await _gestionService.GetByClienteAsync(clienteId, cancellationToken);
            return Ok(ApiResponse<List<GestionClienteDto>>.Ok(gestiones));
        }

        [Authorize(Policy = Permissions.Cobranza_Read)]
        [HttpGet("gestor/{gestorId}")]
        public async Task<IActionResult> GetByGestor(string gestorId, CancellationToken cancellationToken)
        {
            var gestiones = await _gestionService.GetByGestorAsync(gestorId, cancellationToken);
            return Ok(ApiResponse<List<GestionClienteDto>>.Ok(gestiones));
        }

        [Authorize(Policy = Permissions.Cobranza_Read)]
        [HttpGet("pendientes")]
        public async Task<IActionResult> GetPendientes(CancellationToken cancellationToken)
        {
            var gestiones = await _gestionService.GetPendientesAsync(cancellationToken);
            return Ok(ApiResponse<List<GestionClienteDto>>.Ok(gestiones));
        }

        [Authorize(Policy = Permissions.Cobranza_Manage)]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateGestionClienteRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var gestion = await _gestionService.CreateAsync(request, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = gestion.Id },
                    ApiResponse<GestionClienteDto>.Ok(gestion, "Gestión creada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Cobranza_Manage)]
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateGestionClienteRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var gestion = await _gestionService.UpdateAsync(id, request, cancellationToken);
                if (gestion is null)
                    return NotFound(ApiResponse.Failure("Gestión no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<GestionClienteDto>.Ok(gestion, "Gestión actualizada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }
    }
}
