using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ParametrosController : ControllerBase
    {
        private readonly PrestamosDbContext _context;
        private readonly ITenantContext _tenantContext;

        public ParametrosController(PrestamosDbContext context, ITenantContext tenantContext)
        {
            _context = context;
            _tenantContext = tenantContext;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() =>
            Ok(ApiResponse<object>.Ok(await _context.ParametrosGenerales.OrderBy(p => p.Modulo).ThenBy(p => p.Clave).ToListAsync()));

        [HttpGet("{clave}")]
        public async Task<IActionResult> GetByClave(string clave)
        {
            var param = await _context.ParametrosGenerales.FirstOrDefaultAsync(p => p.Clave == clave);
            if (param is null)
                return NotFound(ApiResponse.Failure("Parámetro no encontrado"));
            return Ok(ApiResponse<object>.Ok(param));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ParametroGeneral request)
        {
            var exists = await _context.ParametrosGenerales.AnyAsync(p => p.Clave == request.Clave);
            if (exists)
                return Conflict(ApiResponse.Failure("Ya existe un parámetro con esa clave"));

            var systemPrefixes = new[] { "Consecutivo.", "ReglaNegocio." };
            if (request.EsSistema && !systemPrefixes.Any(p => request.Clave.StartsWith(p)))
                return BadRequest(ApiResponse.Failure("Solo se pueden crear parámetros de sistema con prefijos: Consecutivo.*, ReglaNegocio.*"));

            request.TenantId = _tenantContext.TenantId ?? Guid.Empty;
            _context.ParametrosGenerales.Add(request);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetByClave), new { clave = request.Clave },
                ApiResponse<object>.Ok(request, "Parámetro creado exitosamente"));
        }

        [HttpPut("{clave}")]
        public async Task<IActionResult> Update(string clave, [FromBody] ParametroGeneral request)
        {
            var param = await _context.ParametrosGenerales.FirstOrDefaultAsync(p => p.Clave == clave);
            if (param is null)
                return NotFound(ApiResponse.Failure("Parámetro no encontrado"));

            if (param.EsSistema)
                return StatusCode(StatusCodes.Status403Forbidden,
                    ApiResponse.Failure("Este parámetro es del sistema y no puede modificarse desde la interfaz"));

            param.Valor = request.Valor;
            param.Descripcion = request.Descripcion;
            param.Modulo = request.Modulo;
            await _context.SaveChangesAsync();

            return Ok(ApiResponse<object>.Ok(param, "Parámetro actualizado exitosamente"));
        }
    }
}
