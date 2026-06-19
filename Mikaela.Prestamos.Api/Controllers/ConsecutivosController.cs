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
    public class ConsecutivosController : ControllerBase
    {
        private readonly IConsecutivoService _service;

        public ConsecutivosController(IConsecutivoService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var items = await _service.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<IEnumerable<ConsecutivoDto>>.Ok(items));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var item = await _service.GetByIdAsync(id, cancellationToken);
            if (item is null)
                return NotFound(ApiResponse.Failure("Consecutivo no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<ConsecutivoDto>.Ok(item));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateConsecutivoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var item = await _service.CreateAsync(request, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = item.Id },
                    ApiResponse<ConsecutivoDto>.Ok(item, "Consecutivo creado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateConsecutivoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var item = await _service.UpdateAsync(id, request, cancellationToken);
                if (item is null)
                    return NotFound(ApiResponse.Failure("Consecutivo no encontrado", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<ConsecutivoDto>.Ok(item, "Consecutivo actualizado exitosamente"));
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
                return NotFound(ApiResponse.Failure("Consecutivo no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse.Ok("Consecutivo eliminado exitosamente"));
        }
    }
}
