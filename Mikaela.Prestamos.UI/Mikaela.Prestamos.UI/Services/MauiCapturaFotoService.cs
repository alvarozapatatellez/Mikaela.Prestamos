using Microsoft.Maui.Media;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>Captura una foto con la cámara (MAUI/MediaPicker) y la devuelve como data-URI base64.</summary>
    public class MauiCapturaFotoService : ICapturaFotoService
    {
        public async Task<string?> CapturarBase64Async(CancellationToken ct = default)
        {
            try
            {
                var foto = await MediaPicker.Default.CapturePhotoAsync(
                    new MediaPickerOptions { Title = "Tomar foto" });

                if (foto is null)
                    return null;

                await using var stream = await foto.OpenReadAsync();
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms, ct);

                var bytes = ms.ToArray();
                if (bytes.Length == 0)
                    return null;

                return $"data:image/jpeg;base64,{Convert.ToBase64String(bytes)}";
            }
            catch
            {
                // Permiso denegado, cámara no disponible o cancelación.
                return null;
            }
        }
    }
}
