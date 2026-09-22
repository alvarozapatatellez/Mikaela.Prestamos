namespace Mikaela.Prestamos.Core.Infrastructure.Interfaces
{
    public interface ITenantContext
    {
        Guid? TenantId { get; }
        string? TenantDomain { get; }

        void SetTenantId(Guid tenantId);
        void SetTenantDomain(string tenantDomain);
    }
}
