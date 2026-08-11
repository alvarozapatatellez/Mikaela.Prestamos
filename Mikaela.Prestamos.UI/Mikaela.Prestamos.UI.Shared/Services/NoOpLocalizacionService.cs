namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>No-op para web: no hay GPS disponible en el navegador (sin permisos dedicados).</summary>
    public class NoOpLocalizacionService : ILocalizacionService
    {
        public Task<LocalizacionDto?> GetCurrentAsync(CancellationToken ct = default)
            => Task.FromResult<LocalizacionDto?>(null);
    }
}
