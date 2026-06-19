using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Api.Services;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class SolicitudesCreditoController : ControllerBase
    {
        private readonly ISolicitudCreditoService _solicitudService;
        private readonly ICurrentUserService _currentUser;

        public SolicitudesCreditoController(ISolicitudCreditoService solicitudService, ICurrentUserService currentUser)
        {
            _solicitudService = solicitudService;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var solicitudes = await _solicitudService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<List<SolicitudCreditoDto>>.Ok(solicitudes));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var solicitud = await _solicitudService.GetByIdAsync(id, cancellationToken);
            if (solicitud is null)
                return NotFound(ApiResponse.Failure("Solicitud no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<SolicitudCreditoDto>.Ok(solicitud));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateSolicitudCreditoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var solicitud = await _solicitudService.CreateAsync(request, _currentUser.UserId, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = solicitud.Id },
                    ApiResponse<SolicitudCreditoDto>.Ok(solicitud, "Solicitud creada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSolicitudCreditoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var solicitud = await _solicitudService.UpdateAsync(id, request, cancellationToken);
                if (solicitud is null)
                    return NotFound(ApiResponse.Failure("Solicitud no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<SolicitudCreditoDto>.Ok(solicitud, "Solicitud actualizada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPost("{id:guid}/submit")]
        public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var submitted = await _solicitudService.SubmitAsync(id, cancellationToken);
                if (!submitted)
                    return NotFound(ApiResponse.Failure("Solicitud no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Solicitud enviada a revisión exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Solicitudes_Approve)]
        [HttpPost("{id:guid}/approve")]
        public async Task<IActionResult> Approve(Guid id, [FromBody] AprobarSolicitudCreditoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var prestamo = await _solicitudService.ApproveAsync(id, request, _currentUser.UserId, cancellationToken);
                if (prestamo is null)
                    return NotFound(ApiResponse.Failure("Solicitud no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<PrestamoResultDto>.Ok(prestamo, "Solicitud aprobada y préstamo creado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPost("{id:guid}/reject")]
        public async Task<IActionResult> Reject(Guid id, [FromBody] RejectSolicitudCreditoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var rejected = await _solicitudService.RejectAsync(id, request.Motivo, cancellationToken);
                if (!rejected)
                    return NotFound(ApiResponse.Failure("Solicitud no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Solicitud rechazada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPost("{id:guid}/cancel")]
        public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var cancelled = await _solicitudService.CancelAsync(id, cancellationToken);
                if (!cancelled)
                    return NotFound(ApiResponse.Failure("Solicitud no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Solicitud cancelada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }
    }
}
