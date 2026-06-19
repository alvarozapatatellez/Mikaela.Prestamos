using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class SeedController : ControllerBase
    {
        private readonly PrestamosDbContext _db;
        private readonly ITenantContext _tenantContext;

        public SeedController(PrestamosDbContext db, ITenantContext tenantContext)
        {
            _db = db;
            _tenantContext = tenantContext;
        }

        /// <summary>
        /// Crea los datos por defecto del tenant actual (consecutivos, parámetros y reglas de renovación).
        /// </summary>
        [HttpPost("tenant-defaults")]
        public IActionResult SeedTenantDefaults()
        {
            var tenantId = _tenantContext.TenantId;
            if (tenantId is null)
                return BadRequest(ApiResponse.Failure("No se pudo determinar el tenant actual."));

            DbInitializer.SeedTenantDefaults(_db, tenantId.Value);

            return Ok(ApiResponse<bool>.Ok(true, "Datos por defecto creados correctamente para el tenant actual."));
        }
    }
}
