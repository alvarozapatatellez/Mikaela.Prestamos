using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Services
{
    /// <summary>
    /// No-op para la versión web. El tema se maneja por defecto por el navegador/MudBlazor.
    /// </summary>
    public class WebThemeService : IThemeService
    {
        public Task<bool> GetDarkModeAsync() => Task.FromResult(false);
        public Task SetDarkModeAsync(bool isDarkMode) => Task.CompletedTask;
    }
}
