namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ISeedService
    {
        Task<bool> SeedTenantDefaultsAsync();
    }
}
