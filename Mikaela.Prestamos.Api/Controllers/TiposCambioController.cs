using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Api.Services;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Services;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TiposCambioController : ControllerBase
    {
        private readonly ITipoCambioService _tipoCambioService;
        private readonly ICurrentUserService _currentUser;

        public TiposCambioController(ITipoCambioService tipoCambioService, ICurrentUserService currentUser)
        {
            _tipoCambioService = tipoCambioService;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var list = await _tipoCambioService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<List<TipoCambioDto>>.Ok(list));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var item = await _tipoCambioService.GetByIdAsync(id, cancellationToken);
            if (item is null)
                return NotFound(ApiResponse.Failure("Tipo de cambio no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<TipoCambioDto>.Ok(item));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTipoCambioRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var item = await _tipoCambioService.CreateAsync(request, _currentUser.UserId, cancellationToken);
                return Ok(ApiResponse<TipoCambioDto>.Ok(item, "Tipo de cambio creado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTipoCambioRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var item = await _tipoCambioService.UpdateAsync(id, request, _currentUser.UserId, cancellationToken);
                if (item is null)
                    return NotFound(ApiResponse.Failure("Tipo de cambio no encontrado", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<TipoCambioDto>.Ok(item, "Tipo de cambio actualizado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var deleted = await _tipoCambioService.DeleteAsync(id, _currentUser.UserId, cancellationToken);
                if (!deleted)
                    return NotFound(ApiResponse.Failure("Tipo de cambio no encontrado", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Tipo de cambio eliminado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [HttpPost("convertir")]
        public async Task<IActionResult> Convert([FromBody] ConversionRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _tipoCambioService.ConvertAsync(request, cancellationToken);
                return Ok(ApiResponse<ConversionResultDto>.Ok(result));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }
    }
}
