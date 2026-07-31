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
    public class ContratoTemplatesController : ControllerBase
    {
        private readonly IContratoTemplateService _templateService;

        public ContratoTemplatesController(IContratoTemplateService templateService)
        {
            _templateService = templateService;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Contratos_Read)]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var items = await _templateService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<List<ContratoTemplateDto>>.Ok(items));
        }

        [HttpGet("{id:guid}")]
        [Authorize(Policy = Permissions.Contratos_Read)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var item = await _templateService.GetByIdAsync(id, cancellationToken);
            if (item is null)
                return NotFound(ApiResponse.Failure("Plantilla de contrato no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<ContratoTemplateDto>.Ok(item));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Contratos_Create)]
        public async Task<IActionResult> Create([FromBody] CreateContratoTemplateRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var item = await _templateService.CreateAsync(request, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = item.Id },
                    ApiResponse<ContratoTemplateDto>.Ok(item, "Plantilla de contrato creada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPut("{id:guid}")]
        [Authorize(Policy = Permissions.Contratos_Update)]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateContratoTemplateRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var item = await _templateService.UpdateAsync(id, request, cancellationToken);
                if (item is null)
                    return NotFound(ApiResponse.Failure("Plantilla de contrato no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<ContratoTemplateDto>.Ok(item, "Plantilla de contrato actualizada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Permissions.Contratos_Delete)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            var deleted = await _templateService.DeleteAsync(id, cancellationToken);
            if (!deleted)
                return NotFound(ApiResponse.Failure("Plantilla de contrato no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse.Ok("Plantilla de contrato eliminada exitosamente"));
        }

        [HttpGet("default")]
        [AllowAnonymous]
        public IActionResult GetDefault([FromQuery] string? tipo = null)
        {
            var content = _templateService.GetDefaultContent(tipo);
            return Ok(ApiResponse<string>.Ok(content));
        }
    }
}