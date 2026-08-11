using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Mikaela.Prestamos.UI.Shared.Models;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class CookieAuthenticationStateProvider : AuthenticationStateProvider
    {
        private readonly IAuthService _authService;
        private Task<AuthenticationState>? _currentAuthStateTask;

        public CookieAuthenticationStateProvider(IAuthService authService)
        {
            _authService = authService;
        }

        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            _currentAuthStateTask ??= GetAuthenticationStateCoreAsync();
            return _currentAuthStateTask;
        }

        private async Task<AuthenticationState> GetAuthenticationStateCoreAsync()
        {
            var user = await _authService.GetCurrentUserAsync();
            if (user is null)
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Email, user.Email),
                new("tenantId", user.TenantId.ToString()),
            };

            if (!string.IsNullOrEmpty(user.FullName))
                claims.Add(new Claim(ClaimTypes.Name, user.FullName));
            if (!string.IsNullOrEmpty(user.TenantName))
                claims.Add(new Claim("tenantName", user.TenantName));

            foreach (var role in user.Roles)
                claims.Add(new Claim(ClaimTypes.Role, role));
            foreach (var perm in user.Permissions)
                claims.Add(new Claim("permission", perm));

            var identity = new ClaimsIdentity(claims, "CookieAuth");
            return new AuthenticationState(new ClaimsPrincipal(identity));
        }

        public void NotifyStateChanged()
        {
            _currentAuthStateTask = null;
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
    }
}
