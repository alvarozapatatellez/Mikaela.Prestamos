using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;
        private readonly IIndicadoresService _indicadoresService;
        private readonly ITenantContext _tenantContext;

        public DashboardController(IDashboardService dashboardService, IIndicadoresService indicadoresService, ITenantContext tenantContext)
        {
            _dashboardService = dashboardService;
            _indicadoresService = indicadoresService;
            _tenantContext = tenantContext;
        }

        [HttpGet]
        public async Task<ActionResult<DashboardDto>> GetDashboard(CancellationToken cancellationToken)
        {
            var dashboard = await _dashboardService.GetDashboardAsync(cancellationToken);
            return Ok(ApiResponse<DashboardDto>.Ok(dashboard));
        }

        [HttpGet("indicadores")]
        public async Task<ActionResult<IndicadoresPorGestorDto>> GetIndicadores(
            [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta,
            CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.TenantId
                ?? throw new InvalidOperationException("No se pudo determinar el tenant del usuario.");
            var resultado = await _indicadoresService.GetIndicadoresPorGestorAsync(
                tenantId, desde, hasta, cancellationToken);
            return Ok(ApiResponse<IndicadoresPorGestorDto>.Ok(resultado));
        }
    }
}
