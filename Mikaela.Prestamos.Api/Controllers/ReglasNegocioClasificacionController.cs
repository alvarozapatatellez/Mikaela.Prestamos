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
    public class ReglasNegocioClasificacionController : ControllerBase
    {
        private readonly IReglaNegocioService _service;

        public ReglasNegocioClasificacionController(IReglaNegocioService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetByCategoria([FromQuery] string categoria, CancellationToken cancellationToken)
        {
            var items = await _service.GetByCategoriaAsync(categoria, cancellationToken);
            return Ok(ApiResponse<IEnumerable<ReglaNegocioClasificacionDto>>.Ok(items));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var item = await _service.GetByIdAsync(id, cancellationToken);
            if (item is null)
                return NotFound(ApiResponse.Failure("Regla no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<ReglaNegocioClasificacionDto>.Ok(item));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateReglaNegocioClasificacionRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var item = await _service.CreateAsync(request, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = item.Id },
                    ApiResponse<ReglaNegocioClasificacionDto>.Ok(item, "Regla creada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateReglaNegocioClasificacionRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var item = await _service.UpdateAsync(id, request, cancellationToken);
                if (item is null)
                    return NotFound(ApiResponse.Failure("Regla no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<ReglaNegocioClasificacionDto>.Ok(item, "Regla actualizada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            var deleted = await _service.DeleteAsync(id, cancellationToken);
            if (!deleted)
                return NotFound(ApiResponse.Failure("Regla no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse.Ok("Regla eliminada exitosamente"));
        }
    }
}
