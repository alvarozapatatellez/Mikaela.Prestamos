using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Api.Services;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Application.Services;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;

namespace Mikaela.Prestamos.Api.Controllers
{
    /// <summary>
    /// Trazabilidad de actividades del gestor: todo lo que hace el gestor
    /// (visitas, pagos, captación, solicitudes, cierre diario) queda registrado
    /// como RegistroGestion. Incluye actividades standalone (sin gestión de cobranza).
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class RegistrosGestionController : ControllerBase
    {
        private readonly IRegistroGestionService _registroService;
        private readonly ICurrentUserService _currentUser;
        private readonly ITenantContext _tenantContext;
        private readonly IZonaHorariaService _zonaHoraria;

        public RegistrosGestionController(
            IRegistroGestionService registroService,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            IZonaHorariaService zonaHoraria)
        {
            _registroService = registroService;
            _currentUser = currentUser;
            _tenantContext = tenantContext;
            _zonaHoraria = zonaHoraria;
        }

        /// <summary>Registra una actividad del gestor en la trazabilidad (puede ser standalone: captación, cierre diario, etc.).</summary>
        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateRegistroGestionRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var registro = await _registroService.CreateAsync(request, cancellationToken);
                return Ok(ApiResponse<RegistroGestionDto>.Ok(registro, "Actividad registrada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        /// <summary>Trazabilidad completa del gestor en un período (por defecto hoy).</summary>
        [Authorize(Policy = Permissions.Visitas_ControlTower)]
        [HttpGet("gestor/{gestorId}")]
        public async Task<IActionResult> GetByGestor(string gestorId, [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, CancellationToken cancellationToken)
        {
            var tenantId = ObtenerTenantId();
            var hoy = await _zonaHoraria.ObtenerHoyLocalAsync(tenantId, cancellationToken);

            var desdeUtc = (desde ?? hoy.Date).ToUniversalTime();
            var hastaUtc = (hasta ?? hoy.Date.AddDays(1)).ToUniversalTime();

            var registros = await _registroService.GetByGestorAsync(gestorId, desdeUtc, hastaUtc, cancellationToken);
            return Ok(ApiResponse<List<RegistroGestionDto>>.Ok(registros));
        }

        /// <summary>Registros de una gestión de cobranza específica.</summary>
        [Authorize(Policy = Permissions.Rutas_Read)]
        [HttpGet("{gestionCobranzaId:guid}")]
        public async Task<IActionResult> GetByGestionCobranza(Guid gestionCobranzaId, CancellationToken cancellationToken)
        {
            var registros = await _registroService.GetByGestionCobranzaAsync(gestionCobranzaId, cancellationToken);
            return Ok(ApiResponse<List<RegistroGestionDto>>.Ok(registros));
        }

        private Guid ObtenerTenantId()
        {
            var tenantId = _tenantContext.TenantId;
            if (tenantId is null || tenantId == Guid.Empty)
            {
                var claim = _currentUser.TenantId;
                if (Guid.TryParse(claim, out var parsed))
                    tenantId = parsed;
            }
            if (tenantId is null || tenantId == Guid.Empty)
                throw new InvalidOperationException("No se pudo determinar el tenant del usuario.");
            return tenantId.Value;
        }
    }
}
