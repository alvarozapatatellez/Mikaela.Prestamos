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
        private readonly ISolicitudDocumentoService _documentoService;
        private readonly ICurrentUserService _currentUser;

        public SolicitudesCreditoController(ISolicitudCreditoService solicitudService, ISolicitudDocumentoService documentoService, ICurrentUserService currentUser)
        {
            _solicitudService = solicitudService;
            _documentoService = documentoService;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Solicitudes_Read)]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var solicitudes = await _solicitudService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<List<SolicitudCreditoDto>>.Ok(solicitudes));
        }

        [HttpGet("{id:guid}")]
        [Authorize(Policy = Permissions.Solicitudes_Read)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var solicitud = await _solicitudService.GetByIdAsync(id, cancellationToken);
            if (solicitud is null)
                return NotFound(ApiResponse.Failure("Solicitud no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<SolicitudCreditoDto>.Ok(solicitud));
        }

        [HttpGet("mis-solicitudes")]
        [Authorize]
        public async Task<IActionResult> GetMisSolicitudes(CancellationToken cancellationToken)
        {
            var solicitudes = await _solicitudService.GetMisSolicitudesAsync(_currentUser.UserId, cancellationToken);
            return Ok(ApiResponse<List<SolicitudCreditoDto>>.Ok(solicitudes));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Solicitudes_Create)]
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
        [Authorize(Policy = Permissions.Solicitudes_Update)]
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
        [Authorize(Policy = Permissions.Solicitudes_Update)]
        public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var solicitud = await _solicitudService.SubmitAsync(id, cancellationToken);
                if (solicitud is null)
                    return NotFound(ApiResponse.Failure("Solicitud no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<SolicitudCreditoDto>.Ok(solicitud, "Solicitud enviada a revisión exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPut("mis-solicitudes/{id:guid}")]
        [Authorize]
        public async Task<IActionResult> UpdateOwn(Guid id, [FromBody] UpdateSolicitudCreditoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var solicitud = await _solicitudService.UpdateOwnAsync(id, request, cancellationToken);
                if (solicitud is null)
                    return NotFound(ApiResponse.Failure("Solicitud no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<SolicitudCreditoDto>.Ok(solicitud, "Solicitud actualizada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPost("mis-solicitudes/{id:guid}/submit")]
        [Authorize]
        public async Task<IActionResult> SubmitOwn(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var solicitud = await _solicitudService.SubmitOwnAsync(id, cancellationToken);
                if (solicitud is null)
                    return NotFound(ApiResponse.Failure("Solicitud no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<SolicitudCreditoDto>.Ok(solicitud, "Solicitud enviada a revisión exitosamente"));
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
        [Authorize(Policy = Permissions.Solicitudes_Reject)]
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
        [Authorize(Policy = Permissions.Solicitudes_Update)]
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

        [HttpPost("{id:guid}/assign")]
        [Authorize(Policy = Permissions.Solicitudes_Assign)]
        public async Task<IActionResult> AssignGestor(Guid id, [FromBody] AssignGestorRequest request, CancellationToken cancellationToken)
        {
            var solicitud = await _solicitudService.AssignGestorAsync(id, request.GestorId, cancellationToken);
            if (solicitud is null)
                return NotFound(ApiResponse.Failure("Solicitud de crédito no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<SolicitudCreditoDto>.Ok(solicitud, "Solicitud reasignada exitosamente"));
        }

        [HttpPost("vencer")]
        [Authorize(Policy = Permissions.Solicitudes_Update)]
        public async Task<IActionResult> VencerSolicitudes(CancellationToken cancellationToken)
        {
            var service = HttpContext.RequestServices.GetRequiredService<ISolicitudVencimientoService>();
            var vencidas = await service.VerificarYVencerSolicitudesAsync(cancellationToken);
            return Ok(ApiResponse<object>.Ok(new { vencidas }, $"{vencidas} solicitud(es) vencida(s)"));
        }

        [HttpGet("pendientes-por-cliente/{clienteId:guid}")]
        [Authorize(Policy = Permissions.Solicitudes_Read)]
        public async Task<IActionResult> TieneSolicitudPendiente(Guid clienteId, CancellationToken cancellationToken)
        {
            var resultado = await _solicitudService.TieneSolicitudPendienteAsync(clienteId, cancellationToken);
            return Ok(ApiResponse<object>.Ok(new
            {
                tienePendiente = resultado is not null,
                solicitud = resultado
            }));
        }

        /// <summary>
        /// Fotos de cedula que el cliente ya tiene registradas en solicitudes anteriores.
        /// La renovacion las reutiliza en lugar de pedirle al gestor que las tome otra vez.
        /// </summary>
        [HttpGet("cliente/{clienteId:guid}/cedulas-registradas")]
        [Authorize(Policy = Permissions.Solicitudes_Read)]
        public async Task<IActionResult> CedulasRegistradas(Guid clienteId, CancellationToken cancellationToken)
        {
            var tipos = await _solicitudService.ObtenerTiposCedulaRegistradosAsync(clienteId, cancellationToken);
            return Ok(ApiResponse<object>.Ok(new
            {
                cedulaFrontal = tipos.Any(t => string.Equals(t, "CedulaFrontal", StringComparison.OrdinalIgnoreCase)),
                cedulaPosterior = tipos.Any(t => string.Equals(t, "CedulaPosterior", StringComparison.OrdinalIgnoreCase)),
            }));
        }

        [HttpGet("{id:guid}/documentos")]
        [Authorize(Policy = Permissions.Solicitudes_Read)]
        public async Task<IActionResult> GetDocumentos(Guid id, CancellationToken cancellationToken)
        {
            var documentos = await _documentoService.GetBySolicitudAsync(id, cancellationToken);
            return Ok(ApiResponse<List<SolicitudDocumentoDto>>.Ok(documentos));
        }

        [HttpPost("{id:guid}/documentos")]
        [Authorize(Policy = Permissions.Solicitudes_Update)]
        public async Task<IActionResult> SubirDocumento(Guid id, [FromBody] SubirSolicitudDocumentoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var documento = await _documentoService.SubirAsync(id, request, cancellationToken);
                return CreatedAtAction(nameof(GetDocumentos), new { id }, ApiResponse<SolicitudDocumentoDto>.Ok(documento, "Documento subido exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpDelete("documentos/{documentoId:guid}")]
        [Authorize(Policy = Permissions.Solicitudes_Update)]
        public async Task<IActionResult> EliminarDocumento(Guid documentoId, CancellationToken cancellationToken)
        {
            var eliminado = await _documentoService.EliminarAsync(documentoId, cancellationToken);
            if (!eliminado)
                return NotFound(ApiResponse.Failure("Documento no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse.Ok("Documento eliminado exitosamente"));
        }
    }
}
