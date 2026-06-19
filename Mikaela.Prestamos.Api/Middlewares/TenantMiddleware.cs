using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using System.Security.Claims;

namespace Mikaela.Prestamos.Api.Middlewares
{
    public class TenantMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, PrestamosDbContext db, ILogger<TenantMiddleware> logger)
        {
            if (context.User?.Identity?.IsAuthenticated == true)
            {
                var tenantIdClaim = context.User.FindFirstValue("tenant_id");
                if (Guid.TryParse(tenantIdClaim, out var tenantId))
                {
                    tenantContext.SetTenantId(tenantId);
                    await EnsureTenantDefaultsAsync(db, tenantId, logger);
                }
                else
                {
                    logger.LogWarning("TenantMiddleware: no se pudo parsear el claim tenant_id '{TenantIdClaim}'", tenantIdClaim);
                }
            }
            else
            {
                logger.LogDebug("TenantMiddleware: usuario no autenticado para la ruta {Path}", context.Request.Path);
            }

            await _next(context);
        }

        /// <summary>
        /// Crea los datos por defecto del tenant la primera vez que se detecta un tenant autenticado
        /// y aún no tiene consecutivos configurados.
        /// </summary>
        private static async Task EnsureTenantDefaultsAsync(PrestamosDbContext db, Guid tenantId, ILogger<TenantMiddleware> logger)
        {
            try
            {
                var hasConsecutivos = await db.Consecutivos
                    .IgnoreQueryFilters()
                    .AnyAsync(c => c.TenantId == tenantId);

                logger.LogInformation("TenantMiddleware: tenant {TenantId} tiene consecutivos = {HasConsecutivos}", tenantId, hasConsecutivos);

                if (!hasConsecutivos)
                {
                    logger.LogInformation("TenantMiddleware: creando datos por defecto para tenant {TenantId}", tenantId);
                    DbInitializer.SeedTenantDefaults(db, tenantId);
                    logger.LogInformation("TenantMiddleware: datos por defecto creados para tenant {TenantId}", tenantId);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "TenantMiddleware: error al crear datos por defecto para tenant {TenantId}", tenantId);
                // No bloquear la petición si el seeding falla; se puede usar el endpoint manual.
            }
        }
    }
}
