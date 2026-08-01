using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize(Policy = Permissions.Rutas_Manage)]
    [ApiController]
    [Route("api/[controller]")]
    public class ActividadesController : ControllerBase
    {
        private readonly PrestamosDbContext _context;

        public ActividadesController(PrestamosDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var items = await _context.TiposGestion
                .OrderBy(c => c.Nombre)
                .ToListAsync(cancellationToken);
            var dtos = items.Select(MapToDto).ToList();
            return Ok(ApiResponse<List<TipoGestionDto>>.Ok(dtos));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var item = await _context.TiposGestion.FindAsync([id], cancellationToken);
            if (item is null)
                return NotFound(ApiResponse.Failure("Actividad no encontrada"));
            return Ok(ApiResponse<TipoGestionDto>.Ok(MapToDto(item)));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTipoGestionRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Nombre))
                return BadRequest(ApiResponse.Failure("Debe indicar el nombre de la actividad"));

            var exists = await _context.TiposGestion
                .AnyAsync(c => c.Nombre == request.Nombre, cancellationToken);
            if (exists)
                return Conflict(ApiResponse.Failure("Ya existe una actividad con ese nombre"));

            var entity = new TipoGestion
            {
                TenantId = _context.CurrentTenantId,
                Nombre = request.Nombre.Trim(),
                Descripcion = request.Descripcion,
                ActivaParaVisita = request.ActivaParaVisita,
            };

            _context.TiposGestion.Add(entity);
            await _context.SaveChangesAsync(cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = entity.Id },
                ApiResponse<TipoGestionDto>.Ok(MapToDto(entity), "Actividad creada exitosamente"));
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTipoGestionRequest request, CancellationToken cancellationToken)
        {
            var entity = await _context.TiposGestion.FindAsync([id], cancellationToken);
            if (entity is null)
                return NotFound(ApiResponse.Failure("Actividad no encontrada"));

            if (!string.IsNullOrWhiteSpace(request.Nombre) && request.Nombre != entity.Nombre)
            {
                var exists = await _context.TiposGestion
                    .AnyAsync(c => c.Nombre == request.Nombre && c.Id != id, cancellationToken);
                if (exists)
                    return Conflict(ApiResponse.Failure("Ya existe una actividad con ese nombre"));
                entity.Nombre = request.Nombre.Trim();
            }

            if (request.Descripcion is not null)
                entity.Descripcion = request.Descripcion;
            if (request.ActivaParaVisita.HasValue)
                entity.ActivaParaVisita = request.ActivaParaVisita.Value;

            entity.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return Ok(ApiResponse<TipoGestionDto>.Ok(MapToDto(entity), "Actividad actualizada exitosamente"));
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            var entity = await _context.TiposGestion.FindAsync([id], cancellationToken);
            if (entity is null)
                return NotFound(ApiResponse.Failure("Actividad no encontrada"));

            entity.IsActive = false;
            entity.ActivaParaVisita = false;
            entity.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return Ok(ApiResponse.Ok("Actividad desactivada exitosamente"));
        }

        private static TipoGestionDto MapToDto(TipoGestion entity)
        {
            return new TipoGestionDto
            {
                Id = entity.Id,
                Nombre = entity.Nombre,
                Descripcion = entity.Descripcion,
                IsActive = entity.IsActive,
                ActivaParaVisita = entity.ActivaParaVisita,
            };
        }
    }
}
