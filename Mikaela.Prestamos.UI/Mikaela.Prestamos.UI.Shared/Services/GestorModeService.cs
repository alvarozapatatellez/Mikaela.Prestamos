using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Implementación por defecto (web): detecta el modo gestor por el rol "Gestor".
    /// En MAUI se usa <c>MauiGestorModeService</c>, que además consulta la BD local.
    /// </summary>
    public class GestorModeService : IGestorModeService
    {
        private readonly IAuthService _auth;

        public GestorModeService(IAuthService auth)
        {
            _auth = auth;
        }

        public async Task<bool> IsGestorAsync()
        {
            var user = await _auth.GetCurrentUserAsync();
            return user is not null
                && user.Roles.Any(r => r.Equals("Gestor", StringComparison.OrdinalIgnoreCase));
        }

        public Task<GestorCobranzaDto?> GetGestorAsync() => Task.FromResult<GestorCobranzaDto?>(null);
    }
}
