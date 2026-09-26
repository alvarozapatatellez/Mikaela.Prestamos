using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Mikaela.Prestamos.UI.Shared.Authorization
{
    public class DynamicPermissionAuthorizationPolicyProvider : IAuthorizationPolicyProvider
    {
        private readonly DefaultAuthorizationPolicyProvider _defaultPolicyProvider;

        public DynamicPermissionAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options)
        {
            _defaultPolicyProvider = new DefaultAuthorizationPolicyProvider(options);
        }

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
            => _defaultPolicyProvider.GetDefaultPolicyAsync();

        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
            => _defaultPolicyProvider.GetFallbackPolicyAsync();

        public async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            var registeredPolicy = await _defaultPolicyProvider.GetPolicyAsync(policyName);
            if (registeredPolicy is not null)
                return registeredPolicy;

            var policy = new AuthorizationPolicyBuilder();
            policy.RequireAuthenticatedUser();

            // Un nombre con "|" es un OR: basta con tener cualquiera de los permisos.
            if (policyName.Contains('|'))
            {
                var required = policyName.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                policy.RequireAssertion(context => PlatformOwner.HasAccess(context.User)
                    || required.Any(permission => PlatformOwner.HasPermission(context.User, permission)));
                return policy.Build();
            }

            policy.RequireAssertion(context => PlatformOwner.HasAccess(context.User)
                || PlatformOwner.HasPermission(context.User, policyName));
            return policy.Build();
        }
    }
}
