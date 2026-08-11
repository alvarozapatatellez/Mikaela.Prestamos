namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>No-op para web: no se capturan fotos desde el navegador.</summary>
    public class NoOpCapturaFotoService : ICapturaFotoService
    {
        public Task<string?> CapturarBase64Async(CancellationToken ct = default)
            => Task.FromResult<string?>(null);
    }
}
