namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Captura una foto con la cámara y la devuelve como data-URI base64.
    /// En MAUI usa MediaPicker; en web es un no-op que devuelve null.
    /// </summary>
    public interface ICapturaFotoService
    {
        Task<string?> CapturarBase64Async(CancellationToken ct = default);
    }
}
