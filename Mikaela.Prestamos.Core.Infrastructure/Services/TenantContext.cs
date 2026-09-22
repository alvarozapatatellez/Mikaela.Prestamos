using Mikaela.Prestamos.Core.Infrastructure.Interfaces;

namespace Mikaela.Prestamos.Core.Infrastructure.Services
{
    public class TenantContext : ITenantContext
    {
        public Guid? TenantId { get; private set; }
        public string? TenantDomain { get; private set; }

        public void SetTenantId(Guid tenantId)
        {
            TenantId = tenantId;
        }

        public void SetTenantDomain(string tenantDomain)
        {
            TenantDomain = tenantDomain;
        }
    }
}
