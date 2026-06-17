using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class PlanesPagoController : ControllerBase
    {
        private readonly PrestamosDbContext _context;

        public PlanesPagoController(PrestamosDbContext context)
        {
            _context = context;
        }

        [HttpGet("prestamo/{prestamoId:guid}")]
        public async Task<IActionResult> GetByPrestamo(Guid prestamoId, CancellationToken cancellationToken)
        {
            var plan = await _context.PlanesPago
                .Include(p => p.EstadoCuota)
                .Where(p => p.PrestamoId == prestamoId)
                .OrderBy(p => p.NumeroCuota)
                .ToListAsync(cancellationToken);

            var dto = plan.Select(p => new PlanPagoDto
            {
                NumeroCuota = p.NumeroCuota,
                FechaVencimiento = p.FechaVencimiento,
                MontoCuota = p.MontoCuota,
                Capital = p.Capital,
                Interes = p.Interes,
                SaldoRestante = p.SaldoRestante ?? 0,
                EstadoCuotaId = p.EstadoCuotaId,
                EstadoCuotaNombre = p.EstadoCuota?.Nombre ?? string.Empty,
            }).ToList();

            return Ok(ApiResponse<List<PlanPagoDto>>.Ok(dto));
        }
    }
}
