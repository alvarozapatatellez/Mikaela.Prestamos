using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class CatalogosController : ControllerBase
    {
        private readonly PrestamosDbContext _context;

        public CatalogosController(PrestamosDbContext context)
        {
            _context = context;
        }

        [HttpGet("tipos-documento")]
        public async Task<IActionResult> GetTiposDocumento() =>
            Ok(ApiResponse<object>.Ok(await _context.TiposDocumento.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("tipos-persona")]
        public async Task<IActionResult> GetTiposPersona() =>
            Ok(ApiResponse<object>.Ok(await _context.TiposPersona.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("estados-solicitud")]
        public async Task<IActionResult> GetEstadosSolicitud() =>
            Ok(ApiResponse<object>.Ok(await _context.EstadosSolicitud.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("estados-prestamo")]
        public async Task<IActionResult> GetEstadosPrestamo() =>
            Ok(ApiResponse<object>.Ok(await _context.EstadosPrestamo.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("estados-cuota")]
        public async Task<IActionResult> GetEstadosCuota() =>
            Ok(ApiResponse<object>.Ok(await _context.EstadosCuota.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("metodos-pago")]
        public async Task<IActionResult> GetMetodosPago() =>
            Ok(ApiResponse<object>.Ok(await _context.MetodosPago.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("tipos-prestamo")]
        public async Task<IActionResult> GetTiposPrestamo() =>
            Ok(ApiResponse<object>.Ok(await _context.TiposPrestamo
                .OrderBy(c => c.Nombre)
                .Select(c => new TipoPrestamoDto
                {
                    Id = c.Id,
                    Nombre = c.Nombre,
                    Descripcion = c.Descripcion,
                    TasaDefecto = c.TasaDefecto,
                    PlazoMaximoMeses = c.PlazoMaximoMeses,
                })
                .ToListAsync()));

        [HttpGet("clasificaciones-cliente")]
        public async Task<IActionResult> GetClasificacionesCliente() =>
            Ok(ApiResponse<object>.Ok(await _context.ClasificacionesCliente.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("estados-gestion-cobranza")]
        public async Task<IActionResult> GetEstadosGestionCobranza() =>
            Ok(ApiResponse<object>.Ok(await _context.EstadosGestionCobranza.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("estados-gestion-cliente")]
        public async Task<IActionResult> GetEstadosGestionCliente() =>
            Ok(ApiResponse<object>.Ok(await _context.EstadosGestionCliente.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("tipos-gestion")]
        public async Task<IActionResult> GetTiposGestion() =>
            Ok(ApiResponse<object>.Ok(await _context.TiposGestion
                .Where(c => c.IsActive)
                .OrderBy(c => c.Nombre)
                .ToListAsync()));

        [HttpGet("estados-agenda")]
        public async Task<IActionResult> GetEstadosAgenda() =>
            Ok(ApiResponse<object>.Ok(await _context.EstadosAgenda.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("tipos-visita")]
        public async Task<IActionResult> GetTiposVisita() =>
            Ok(ApiResponse<object>.Ok(await _context.TiposVisita.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("estados-ruta")]
        public async Task<IActionResult> GetEstadosRuta() =>
            Ok(ApiResponse<object>.Ok(await _context.EstadosRuta.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("tipos-acceso")]
        public async Task<IActionResult> GetTiposAcceso() =>
            Ok(ApiResponse<object>.Ok(await _context.TiposAcceso.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("condiciones-fiscales")]
        public async Task<IActionResult> GetCondicionesFiscales() =>
            Ok(ApiResponse<object>.Ok(await _context.CondicionesFiscales.OrderBy(c => c.Nombre).ToListAsync()));

        [HttpGet("monedas")]
        public async Task<IActionResult> GetMonedas() =>
            Ok(ApiResponse<object>.Ok(await _context.Monedas.OrderBy(m => m.Codigo).ToListAsync()));

        [HttpGet("tipos-cuota")]
        public async Task<IActionResult> GetTiposCuota() =>
            Ok(ApiResponse<object>.Ok(await _context.TiposCuota
                .OrderBy(c => c.Nombre)
                .Select(c => new TipoCuotaDto
                {
                    Id = c.Id,
                    Nombre = c.Nombre,
                    Descripcion = c.Descripcion,
                    DiasPeriodo = c.DiasPeriodo,
                    PeriodosPorAnio = c.PeriodosPorAnio,
                })
                .ToListAsync()));

        [HttpGet("entidades-consecutivo")]
        public async Task<IActionResult> GetEntidadesConsecutivo() =>
            Ok(ApiResponse<object>.Ok(await _context.EntidadesConsecutivo
                .Where(e => e.RequiereConsecutivo)
                .OrderBy(e => e.Orden)
                .Select(e => new { e.Id, e.Codigo, e.Nombre, e.Descripcion })
                .ToListAsync()));
    }
}
