using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Detección de modo gestor para MAUI: verifica el rol "Gestor" y, como
    /// respaldo offline, si el AuthUserId del usuario existe en la tabla local de gestores.
    /// </summary>
    public class MauiGestorModeService : IGestorModeService
    {
        private readonly IAuthService _auth;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;

        public MauiGestorModeService(IAuthService auth, IDbContextFactory<LocalDbContext> dbFactory)
        {
            _auth = auth;
            _dbFactory = dbFactory;
        }

        public async Task<bool> IsGestorAsync()
        {
            var user = await _auth.GetCurrentUserAsync();
            if (user is null)
                return false;

            if (user.Roles.Any(r => r.Equals("Gestor", StringComparison.OrdinalIgnoreCase)))
                return true;

            try
            {
                await using var db = await _dbFactory.CreateDbContextAsync();
                return await db.Gestores.AnyAsync(g => g.AuthUserId == user.UserId.ToString());
            }
            catch
            {
                return false;
            }
        }

        public async Task<GestorCobranzaDto?> GetGestorAsync()
        {
            var user = await _auth.GetCurrentUserAsync();
            if (user is null)
                return null;

            try
            {
                await using var db = await _dbFactory.CreateDbContextAsync();
                var gestor = await db.Gestores
                    .FirstOrDefaultAsync(g => g.AuthUserId == user.UserId.ToString());

                if (gestor is null)
                    return null;

                return new GestorCobranzaDto
                {
                    Id = gestor.Id,
                    AuthUserId = gestor.AuthUserId,
                    NombreCompleto = gestor.NombreCompleto,
                    Telefono = gestor.Telefono,
                    Email = gestor.Email,
                    IsActive = gestor.IsActive
                };
            }
            catch
            {
                return null;
            }
        }
    }
}
