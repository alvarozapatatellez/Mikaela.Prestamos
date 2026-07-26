using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Api.Controllers
{
    [ApiController]
    [Route("api/simulador")]
    [Authorize]
    public class SimuladorController : ControllerBase
    {
        private readonly ISimuladorService _simuladorService;

        public SimuladorController(ISimuladorService simuladorService)
        {
            _simuladorService = simuladorService;
        }

        [HttpPost("calcular")]
        public async Task<IActionResult> Calcular([FromBody] SimuladorCuotaRequest request, CancellationToken cancellationToken)
        {
            var resultado = await _simuladorService.CalcularAsync(request, cancellationToken);
            return Ok(ApiResponse<SimuladorCuotaResponse>.Ok(resultado));
        }
    }
}
