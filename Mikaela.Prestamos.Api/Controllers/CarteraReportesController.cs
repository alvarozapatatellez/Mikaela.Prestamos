using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class CarteraReportesController : ControllerBase
    {
        private readonly ICarteraReportesService _service;

        public CarteraReportesController(ICarteraReportesService service)
        {
            _service = service;
        }

        [Authorize(Policy = Permissions.PrestamosReportes_CarteraEstado + "|" + Permissions.PrestamosReportes_Read)]
        [HttpGet("por-estado")]
        public async Task<ActionResult<ApiResponse<List<CarteraPorEstadoDto>>>> GetPorEstado(CancellationToken ct)
        {
            var data = await _service.GetCarteraPorEstadoAsync(ct);
            return Ok(ApiResponse<List<CarteraPorEstadoDto>>.Ok(data));
        }

        [Authorize(Policy = Permissions.PrestamosReportes_Mora + "|" + Permissions.PrestamosReportes_Read)]
        [HttpGet("mora-por-rangos")]
        public async Task<ActionResult<ApiResponse<List<MoraRangoDto>>>> GetMoraPorRangos(CancellationToken ct)
        {
            var data = await _service.GetMoraPorRangosAsync(ct);
            return Ok(ApiResponse<List<MoraRangoDto>>.Ok(data));
        }

        [Authorize(Policy = Permissions.PrestamosReportes_DesembolsosPagos + "|" + Permissions.PrestamosReportes_Read)]
        [HttpGet("desembolsos-vs-pagos")]
        public async Task<ActionResult<ApiResponse<List<DesembolsoPagoPeriodoDto>>>> GetDesembolsosVsPagos(
            [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, CancellationToken ct)
        {
            var data = await _service.GetDesembolsosVsPagosAsync(desde, hasta, ct);
            return Ok(ApiResponse<List<DesembolsoPagoPeriodoDto>>.Ok(data));
        }

        [Authorize(Policy = Permissions.PrestamosReportes_VencimientoClientes + "|" + Permissions.PrestamosReportes_Read)]
        [HttpGet("vencimiento-por-clientes")]
        public async Task<ActionResult<ApiResponse<VencimientoCarteraReporteDto>>> GetVencimientoPorClientes(CancellationToken ct)
        {
            var data = await _service.GetVencimientoPorClientesAsync(ct);
            return Ok(ApiResponse<VencimientoCarteraReporteDto>.Ok(data));
        }

        [Authorize(Policy = Permissions.PrestamosReportes_RankingGestores + "|" + Permissions.PrestamosReportes_Read)]
        [HttpGet("ranking-gestores")]
        public async Task<ActionResult<ApiResponse<List<RankingGestorDto>>>> GetRankingGestores(
            [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, CancellationToken ct)
        {
            var data = await _service.GetRankingGestoresAsync(desde, hasta, ct);
            return Ok(ApiResponse<List<RankingGestorDto>>.Ok(data));
        }

        [Authorize(Policy = Permissions.PrestamosReportes_CarteraGestor + "|" + Permissions.PrestamosReportes_Read)]
        [HttpGet("cartera-por-gestor")]
        public async Task<ActionResult<ApiResponse<List<CarteraPorGestorDto>>>> GetCarteraPorGestor(CancellationToken ct)
        {
            var data = await _service.GetCarteraPorGestorAsync(ct);
            return Ok(ApiResponse<List<CarteraPorGestorDto>>.Ok(data));
        }

        [Authorize(Policy = Permissions.PrestamosReportes_CobranzaDiaria + "|" + Permissions.PrestamosReportes_Read)]
        [HttpGet("cobranza-diaria")]
        public async Task<ActionResult<ApiResponse<List<CobranzaDiariaDto>>>> GetCobranzaDiaria(
            [FromQuery] DateOnly fecha, [FromQuery] string? gestorId, CancellationToken ct)
        {
            var data = await _service.GetCobranzaDiariaAsync(fecha, gestorId, ct);
            return Ok(ApiResponse<List<CobranzaDiariaDto>>.Ok(data));
        }
    }
}
