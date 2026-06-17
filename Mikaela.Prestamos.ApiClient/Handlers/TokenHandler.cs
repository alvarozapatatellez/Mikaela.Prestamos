using Microsoft.AspNetCore.Components;
using System.Net;
using System.Net.Http.Headers;

namespace Mikaela.Prestamos.ApiClient.Handlers
{
    public class TokenHandler : DelegatingHandler
    {
        private readonly ITokenProvider _tokenProvider;
        private readonly NavigationManager _navigation;

        public TokenHandler(ITokenProvider tokenProvider, NavigationManager navigation)
        {
            _tokenProvider = tokenProvider;
            _navigation = navigation;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var token = await _tokenProvider.GetTokenAsync();
            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            HttpResponseMessage response;
            try
            {
                response = await base.SendAsync(request, ct);
            }
            catch (HttpRequestException)
            {
                await _tokenProvider.RemoveTokenAsync();
                _navigation.NavigateTo("/login", forceLoad: true);
                throw;
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await _tokenProvider.RemoveTokenAsync();
                _navigation.NavigateTo("/login", forceLoad: true);
            }

            return response;
        }
    }

    public interface ITokenProvider
    {
        Task<string?> GetTokenAsync();
        Task RemoveTokenAsync();
    }
}