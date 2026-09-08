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
    /// Cierres diarios del gestor: cuadre de la jornada por gestor y fecha.
    /// Los cierres diarios permiten totalizar cierres mensuales por gestor.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class CierresDiariosController : ControllerBase
    {
        private readonly ICierreDiarioService _cierreService;
        private readonly ICurrentUserService _currentUser;
        private readonly ITenantContext _tenantContext;
        private readonly IZonaHorariaService _zonaHoraria;

        public CierresDiariosController(
            ICierreDiarioService cierreService,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            IZonaHorariaService zonaHoraria)
        {
            _cierreService = cierreService;
            _currentUser = currentUser;
            _tenantContext = tenantContext;
            _zonaHoraria = zonaHoraria;
        }

        /// <summary>Registra o actualiza el cierre diario del gestor (uno por gestor y fecha).</summary>
        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost]
        public async Task<IActionResult> Upsert([FromBody] UpsertCierreDiarioRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var cierre = await _cierreService.UpsertAsync(request, cancellationToken);
                return Ok(ApiResponse<CierreDiarioDto>.Ok(cierre, "Cierre diario guardado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        /// <summary>Cierres diarios de un gestor en un período (por defecto hoy).</summary>
        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpGet("gestor/{gestorId}")]
        public async Task<IActionResult> GetByGestor(string gestorId, [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, CancellationToken cancellationToken)
        {
            var tenantId = ObtenerTenantId();
            var hoy = await _zonaHoraria.ObtenerHoyLocalAsync(tenantId, cancellationToken);

            var desdeLocal = (desde ?? hoy.Date);
            var hastaLocal = (hasta ?? hoy.Date);

            var cierres = await _cierreService.GetByGestorAsync(gestorId, desdeLocal, hastaLocal, cancellationToken);
            return Ok(ApiResponse<List<CierreDiarioDto>>.Ok(cierres));
        }

        /// <summary>Cierres diarios de todos los gestores en un rango de fechas (para reportes).</summary>
        [Authorize(Policy = Permissions.Visitas_ControlTower)]
        [HttpGet("rango")]
        public async Task<IActionResult> GetRango([FromQuery] DateTime desde, [FromQuery] DateTime hasta, CancellationToken cancellationToken)
        {
            var cierres = await _cierreService.GetRangoAsync(desde, hasta, cancellationToken);
            return Ok(ApiResponse<List<CierreDiarioDto>>.Ok(cierres));
        }

        /// <summary>Resumen mensual por gestor (totaliza los cierres diarios del mes).</summary>
        [Authorize(Policy = Permissions.Visitas_ControlTower)]
        [HttpGet("resumen-mensual")]
        public async Task<IActionResult> ResumenMensual([FromQuery] int anio, [FromQuery] int mes, [FromQuery] string? gestorId, CancellationToken cancellationToken)
        {
            var resumen = await _cierreService.ResumenMensualAsync(anio, mes, gestorId, cancellationToken);
            return Ok(ApiResponse<List<ResumenCierreMensualDto>>.Ok(resumen));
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
