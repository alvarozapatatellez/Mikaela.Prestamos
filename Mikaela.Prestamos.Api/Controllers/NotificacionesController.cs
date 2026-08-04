using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class NotificacionesController : ControllerBase
    {
        private readonly INotificacionService _notificacionService;

        public NotificacionesController(INotificacionService notificacionService)
        {
            _notificacionService = notificacionService;
        }

        [HttpGet]
        public async Task<ActionResult<NotificacionesResumenDto>> GetResumen(CancellationToken cancellationToken)
        {
            var resumen = await _notificacionService.ObtenerResumenAsync(50, cancellationToken);
            return Ok(ApiResponse<NotificacionesResumenDto>.Ok(resumen));
        }

        [HttpGet("no-leidas")]
        public async Task<ActionResult<int>> GetNoLeidas(CancellationToken cancellationToken)
        {
            var count = await _notificacionService.ContarNoLeidasAsync(cancellationToken);
            return Ok(ApiResponse<int>.Ok(count));
        }

        [HttpPost("{id:guid}/leida")]
        public async Task<IActionResult> MarcarLeida(Guid id, CancellationToken cancellationToken)
        {
            await _notificacionService.MarcarComoLeidaAsync(id, cancellationToken);
            return Ok(ApiResponse<object>.Ok(new { }));
        }

        [HttpPost("marcar-todas-leidas")]
        public async Task<IActionResult> MarcarTodasLeidas(CancellationToken cancellationToken)
        {
            await _notificacionService.MarcarTodasComoLeidasAsync(cancellationToken);
            return Ok(ApiResponse<object>.Ok(new { }));
        }
    }
}
