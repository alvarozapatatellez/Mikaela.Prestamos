using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Services
{
    public class CookieTorreControlTokenProvider : ITorreControlTokenProvider
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ServerAccessTokenStore _accessTokenStore;

        public CookieTorreControlTokenProvider(IHttpContextAccessor httpContextAccessor, ServerAccessTokenStore accessTokenStore)
        {
            _httpContextAccessor = httpContextAccessor;
            _accessTokenStore = accessTokenStore;
        }

        public Task<string?> GetAccessTokenAsync()
        {
            var userId = _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            var accessToken = string.IsNullOrEmpty(userId) ? null : _accessTokenStore.Get(userId);
            return Task.FromResult(string.IsNullOrEmpty(accessToken) ? null : accessToken);
        }

        public Task<string?> GetHubUrlAsync() => Task.FromResult<string?>(null);
    }
}
