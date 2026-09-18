using Microsoft.Maui.Storage;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Persiste la preferencia de tema oscuro/claro en MAUI Preferences.
    /// La clave incluye el UserId para que cada usuario tenga su propia preferencia en el dispositivo.
    /// </summary>
    public class MauiThemeService : IThemeService
    {
        private const string KeyPrefix = "app_dark_mode";
        private readonly IAuthService _auth;

        public MauiThemeService(IAuthService auth)
        {
            _auth = auth;
        }

        public async Task<bool> GetDarkModeAsync()
        {
            var user = await _auth.GetCurrentUserAsync();
            var key = GetKey(user);
            return Preferences.Get(key, false);
        }

        public async Task SetDarkModeAsync(bool isDarkMode)
        {
            var user = await _auth.GetCurrentUserAsync();
            var key = GetKey(user);
            Preferences.Set(key, isDarkMode);
        }

        private static string GetKey(Shared.Models.UserInfo? user)
        {
            return user is null ? KeyPrefix : $"{KeyPrefix}_{user.UserId}";
        }
    }
}
