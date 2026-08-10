using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ClasificacionesController : ControllerBase
    {
        private readonly PrestamosDbContext _context;

        public ClasificacionesController(PrestamosDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var items = await _context.ClasificacionesCliente
                .OrderBy(c => c.Nombre)
                .ToListAsync(cancellationToken);
            var dtos = items.Select(MapToDto).ToList();
            return Ok(ApiResponse<List<ClasificacionDto>>.Ok(dtos));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var item = await _context.ClasificacionesCliente.FindAsync([id], cancellationToken);
            if (item is null)
                return NotFound(ApiResponse.Failure("Clasificación no encontrada"));
            return Ok(ApiResponse<ClasificacionDto>.Ok(MapToDto(item)));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateClasificacionRequest request, CancellationToken cancellationToken)
        {
            var exists = await _context.ClasificacionesCliente
                .AnyAsync(c => c.Nombre == request.Nombre, cancellationToken);
            if (exists)
                return Conflict(ApiResponse.Failure("Ya existe una clasificación con ese nombre"));

            var entity = new ClasificacionCliente
            {
                TenantId = _context.CurrentTenantId,
                Nombre = request.Nombre,
                Descripcion = request.Descripcion
            };

            _context.ClasificacionesCliente.Add(entity);
            await _context.SaveChangesAsync(cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = entity.Id },
                ApiResponse<ClasificacionDto>.Ok(MapToDto(entity), "Clasificación creada exitosamente"));
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateClasificacionRequest request, CancellationToken cancellationToken)
        {
            var entity = await _context.ClasificacionesCliente.FindAsync([id], cancellationToken);
            if (entity is null)
                return NotFound(ApiResponse.Failure("Clasificación no encontrada"));

            if (request.Nombre is not null)
            {
                var duplicate = await _context.ClasificacionesCliente
                    .AnyAsync(c => c.Id != id && c.Nombre == request.Nombre, cancellationToken);
                if (duplicate)
                    return Conflict(ApiResponse.Failure("Ya existe otra clasificación con ese nombre"));

                entity.Nombre = request.Nombre;
            }

            if (request.Descripcion is not null)
                entity.Descripcion = request.Descripcion;

            entity.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return Ok(ApiResponse<ClasificacionDto>.Ok(MapToDto(entity), "Clasificación actualizada exitosamente"));
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            var entity = await _context.ClasificacionesCliente.FindAsync([id], cancellationToken);
            if (entity is null)
                return NotFound(ApiResponse.Failure("Clasificación no encontrada"));

            entity.IsActive = false;
            entity.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return Ok(ApiResponse.Ok("Clasificación desactivada exitosamente"));
        }

        private static ClasificacionDto MapToDto(ClasificacionCliente entity)
        {
            return new ClasificacionDto
            {
                Id = entity.Id,
                Nombre = entity.Nombre,
                Descripcion = entity.Descripcion,
                IsActive = entity.IsActive
            };
        }
    }
}
