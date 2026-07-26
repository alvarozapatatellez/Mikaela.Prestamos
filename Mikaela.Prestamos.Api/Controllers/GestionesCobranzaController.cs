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
    public class GestionesCobranzaController : ControllerBase
    {
        private readonly IGestionCobranzaService _gestionService;
        private readonly IRegistroGestionService _registroService;

        public GestionesCobranzaController(
            IGestionCobranzaService gestionService,
            IRegistroGestionService registroService)
        {
            _gestionService = gestionService;
            _registroService = registroService;
        }

        [Authorize(Policy = Permissions.Cobranza_Read)]
        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var gestiones = await _gestionService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<List<GestionCobranzaDto>>.Ok(gestiones));
        }

        [Authorize(Policy = Permissions.Cobranza_Read)]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var gestion = await _gestionService.GetByIdAsync(id, cancellationToken);
            if (gestion is null)
                return NotFound(ApiResponse.Failure("Gestión no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<GestionCobranzaDto>.Ok(gestion));
        }

        [Authorize(Policy = Permissions.Cobranza_Read)]
        [HttpGet("gestor/{gestorId}")]
        public async Task<IActionResult> GetByGestor(string gestorId, CancellationToken cancellationToken)
        {
            var gestiones = await _gestionService.GetByGestorAsync(gestorId, cancellationToken);
            return Ok(ApiResponse<List<GestionCobranzaDto>>.Ok(gestiones));
        }

        [Authorize(Policy = Permissions.Cobranza_Read)]
        [HttpGet("prestamo/{prestamoId:guid}")]
        public async Task<IActionResult> GetByPrestamo(Guid prestamoId, CancellationToken cancellationToken)
        {
            var gestiones = await _gestionService.GetByPrestamoAsync(prestamoId, cancellationToken);
            return Ok(ApiResponse<List<GestionCobranzaDto>>.Ok(gestiones));
        }

        [Authorize(Policy = Permissions.Cobranza_Manage)]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateGestionCobranzaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var gestion = await _gestionService.CreateAsync(request, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = gestion.Id },
                    ApiResponse<GestionCobranzaDto>.Ok(gestion, "Gestión creada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Cobranza_Assign)]
        [HttpPatch("{id:guid}/asignar-gestor")]
        public async Task<IActionResult> AsignarGestor(Guid id, [FromBody] AsignarGestorRequest request, CancellationToken cancellationToken)
        {
            var gestion = await _gestionService.AsignarGestorAsync(id, request, cancellationToken);
            if (gestion is null)
                return NotFound(ApiResponse.Failure("Gestión no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<GestionCobranzaDto>.Ok(gestion, "Gestor asignado exitosamente"));
        }

        [Authorize(Policy = Permissions.Cobranza_Read)]
        [HttpGet("{id:guid}/registros")]
        public async Task<IActionResult> GetRegistros(Guid id, CancellationToken cancellationToken)
        {
            var registros = await _gestionService.GetRegistrosAsync(id, cancellationToken);
            return Ok(ApiResponse<List<RegistroGestionDto>>.Ok(registros));
        }

        [Authorize(Policy = Permissions.Cobranza_Manage)]
        [HttpPost("{id:guid}/registros")]
        public async Task<IActionResult> CrearRegistro(Guid id, [FromBody] CreateRegistroGestionRequest request, CancellationToken cancellationToken)
        {
            try
            {
                request.GestionCobranzaId = id;
                var registro = await _registroService.CreateAsync(request, cancellationToken);
                return CreatedAtAction(nameof(GetRegistros), new { id },
                    ApiResponse<RegistroGestionDto>.Ok(registro, "Registro creado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }
    }
}
