using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Services;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class GestoresCobranzaController : ControllerBase
    {
        private readonly IGestorCobranzaService _gestorService;

        public GestoresCobranzaController(IGestorCobranzaService gestorService)
        {
            _gestorService = gestorService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var gestores = await _gestorService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<List<GestorCobranzaDto>>.Ok(gestores));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var gestor = await _gestorService.GetByIdAsync(id, cancellationToken);
            if (gestor is null)
                return NotFound(ApiResponse.Failure("Gestor no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<GestorCobranzaDto>.Ok(gestor));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateGestorCobranzaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var gestor = await _gestorService.CreateAsync(request, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = gestor.Id },
                    ApiResponse<GestorCobranzaDto>.Ok(gestor, "Gestor creado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateGestorCobranzaRequest request, CancellationToken cancellationToken)
        {
            var gestor = await _gestorService.UpdateAsync(id, request, cancellationToken);
            if (gestor is null)
                return NotFound(ApiResponse.Failure("Gestor no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<GestorCobranzaDto>.Ok(gestor, "Gestor actualizado exitosamente"));
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            var deleted = await _gestorService.DeleteAsync(id, cancellationToken);
            if (!deleted)
                return NotFound(ApiResponse.Failure("Gestor no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse.Ok("Gestor desactivado exitosamente"));
        }
    }
}
