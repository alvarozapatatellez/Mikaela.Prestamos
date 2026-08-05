using Microsoft.AspNetCore.Http;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Services
{
    public class CookieTorreControlTokenProvider : ITorreControlTokenProvider
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CookieTorreControlTokenProvider(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public Task<string?> GetAccessTokenAsync()
        {
            var accessToken = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];
            return Task.FromResult(string.IsNullOrEmpty(accessToken) ? null : accessToken);
        }

        public Task<string?> GetHubUrlAsync() => Task.FromResult<string?>(null);
    }
}
