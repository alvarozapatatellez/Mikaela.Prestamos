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

                    var email = context.User.FindFirstValue(ClaimTypes.Email);
                    if (!string.IsNullOrWhiteSpace(email))
                    {
                        var atIndex = email.LastIndexOf('@');
                        if (atIndex > 0 && atIndex < email.Length - 1)
                        {
                            tenantContext.SetTenantDomain(email[(atIndex + 1)..].Trim().ToLowerInvariant());
                        }
                    }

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
                logger.LogInformation("TenantMiddleware: ejecutando seed idempotente para tenant {TenantId}", tenantId);
                DbInitializer.SeedTenantDefaults(db, tenantId);
                logger.LogInformation("TenantMiddleware: seed completado para tenant {TenantId}", tenantId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "TenantMiddleware: error al crear datos por defecto para tenant {TenantId}", tenantId);
            }
        }
    }
}
