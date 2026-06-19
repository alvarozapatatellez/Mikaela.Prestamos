using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class SeedService : ISeedService
    {
        private readonly IApiService _api;
        public SeedService(IApiService api) => _api = api;

        public Task<bool> SeedTenantDefaultsAsync() => _api.PostAsync<bool>("seed/tenant-defaults", new { });
    }
}
