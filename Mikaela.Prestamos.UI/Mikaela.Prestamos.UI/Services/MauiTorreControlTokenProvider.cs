using Microsoft.Extensions.Configuration;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    public class MauiTorreControlTokenProvider : ITorreControlTokenProvider
    {
        private const string TokenKey = "access_token";

        private readonly IConfiguration _configuration;

        public MauiTorreControlTokenProvider(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<string?> GetAccessTokenAsync()
        {
            var token = await SecureStorage.Default.GetAsync(TokenKey);
            return string.IsNullOrEmpty(token) ? null : token;
        }

        public Task<string?> GetHubUrlAsync()
        {
            var apiUrl = _configuration["PrestamosApi:Url"] ?? "http://localhost:3031";
            return Task.FromResult<string?>($"{apiUrl.TrimEnd('/')}/hubs/visitas");
        }
    }
}
