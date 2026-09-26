using System.Security.Claims;

namespace Mikaela.Prestamos.Api.Authorization
{
    /// <summary>
    /// El admin de la empresa propietaria (propietario de la plataforma) es superusuario:
    /// puede hacer cualquier cosa en cualquier modulo, igual que en Auth. Se reconoce por el
    /// claim is_platform_owner que viaja en el JWT y se reenvia intacto al API de Auth.
    ///
    /// No es un metodo de extension a proposito: convive con los HasPermission de
    /// UserPermissionsExtensions sin generar ambiguedad.
    /// </summary>
    public static class PlatformOwner
    {
        public static bool HasAccess(ClaimsPrincipal? user)
            => user?.Claims.Any(c => c.Type == "is_platform_owner" && c.Value == "true") == true;

        public static bool HasPermission(ClaimsPrincipal? user, string permission)
            => HasAccess(user)
                || (user?.Claims ?? Enumerable.Empty<Claim>()).Any(c =>
                    c.Type == "permission" && string.Equals(c.Value, permission, StringComparison.OrdinalIgnoreCase));

        public static bool HasAnyPermission(ClaimsPrincipal? user, IEnumerable<string> permissions)
            => HasAccess(user) || permissions.Any(p => HasPermission(user, p));
    }
}
