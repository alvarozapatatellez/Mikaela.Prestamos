namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Persiste la preferencia de tema oscuro/claro del usuario.
    /// En MAUI se almacena en Preferences; en web puede ser no-op o localStorage.
    /// </summary>
    public interface IThemeService
    {
        Task<bool> GetDarkModeAsync();
        Task SetDarkModeAsync(bool isDarkMode);
    }
}
