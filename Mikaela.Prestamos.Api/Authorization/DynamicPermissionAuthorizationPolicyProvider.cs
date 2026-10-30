using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Mikaela.Prestamos.Api.Authorization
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
            // Si la política ya está registrada (por ejemplo "RequireAuthenticated"), úsala.
            var registeredPolicy = await _defaultPolicyProvider.GetPolicyAsync(policyName);
            if (registeredPolicy is not null)
                return registeredPolicy;

            // Cualquier otro nombre de política se interpreta como un permiso que debe venir en el token.
            var policy = new AuthorizationPolicyBuilder();
            policy.RequireAuthenticatedUser();

            // Un nombre con "|" es un OR: basta con tener cualquiera de los permisos.
            // Se usa para que el permiso maestro (p.ej. Reportes.Read) siga dando acceso
            // a los endpoints que ahora exigen un permiso granular por reporte.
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
