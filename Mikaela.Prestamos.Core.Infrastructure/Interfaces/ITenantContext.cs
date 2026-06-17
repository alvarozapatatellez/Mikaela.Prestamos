namespace Mikaela.Prestamos.Core.Infrastructure.Interfaces
{
    public interface ITenantContext
    {
        Guid? TenantId { get; }
        void SetTenantId(Guid tenantId);
    }
}
