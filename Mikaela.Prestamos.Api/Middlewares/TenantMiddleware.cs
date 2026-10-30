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

        public async Task InvokeAsync(
            HttpContext context,
            ITenantContext tenantContext,
            ITenantConnectionResolver connectionResolver,
            ILogger<TenantMiddleware> logger)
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

                    // Antes de construir el DbContext: la fabrica elige la base segun la
                    // conexion que se deja cacheada para este tenant (dedicada o compartida).
                    await WarmConnectionAsync(connectionResolver, tenantId, context.RequestAborted, logger);

                    var db = context.RequestServices.GetRequiredService<PrestamosDbContext>();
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
        /// Deja cacheada la conexion del tenant. El resolver nunca lanza: si Auth no responde
        /// se sigue con la base compartida.
        /// </summary>
        private static async Task WarmConnectionAsync(
            ITenantConnectionResolver connectionResolver,
            Guid tenantId,
            CancellationToken cancellationToken,
            ILogger<TenantMiddleware> logger)
        {
            try
            {
                await connectionResolver.GetDedicatedConnectionAsync(tenantId, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "TenantMiddleware: fallo al resolver la conexion del tenant {TenantId}", tenantId);
            }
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
