using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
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

        public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
        {
            if (context.User?.Identity?.IsAuthenticated == true)
            {
                var tenantIdClaim = context.User.FindFirstValue("tenant_id");
                if (Guid.TryParse(tenantIdClaim, out var tenantId))
                {
                    tenantContext.SetTenantId(tenantId);
                }
            }

            await _next(context);
        }
    }
}
