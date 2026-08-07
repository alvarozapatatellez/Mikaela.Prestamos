using Microsoft.Extensions.Caching.Memory;

namespace Mikaela.Prestamos.UI.Web.Services
{
    public class ServerAccessTokenStore
    {
        private readonly IMemoryCache _cache;
        private const string Prefix = "access_token:";

        public ServerAccessTokenStore(IMemoryCache cache)
        {
            _cache = cache;
        }

        public void Set(string userId, string accessToken, DateTimeOffset expiresAt)
        {
            _cache.Set(Prefix + userId, accessToken, new MemoryCacheEntryOptions
            {
                AbsoluteExpiration = expiresAt
            });
        }

        public string? Get(string userId)
        {
            return _cache.TryGetValue(Prefix + userId, out var value) ? value as string : null;
        }

        public void Remove(string userId)
        {
            _cache.Remove(Prefix + userId);
        }
    }
}
