using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// No-op para la versión web/WASM. El tema se maneja por defecto por el navegador/MudBlazor.
    /// </summary>
    public class WebThemeService : IThemeService
    {
        public Task<bool> GetDarkModeAsync() => Task.FromResult(false);
        public Task SetDarkModeAsync(bool isDarkMode) => Task.CompletedTask;
    }
}
