using Microsoft.Maui.Graphics;
using Microsoft.Maui.Media;
using Mikaela.Prestamos.UI.Shared.Services;
using IImage = Microsoft.Maui.Graphics.IImage;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Captura una foto con la cámara (MAUI/MediaPicker) y la devuelve como data-URI base64,
    /// comprimida para cumplir el límite del servidor (2 MB decodificados), igual que hace
    /// la web con compressImageToSize: la cámara entrega JPEG de 3-8 MB y sin compresión la
    /// solicitud se rechaza por tamaño.
    ///
    /// Estrategia (la misma del algoritmo JS): reducir a 1920px, bajar la calidad del JPEG
    /// y, si aún pesa, encoger la imagen hasta 640px. Devuelve el mejor resultado que cumpla
    /// o el más chico obtenido.
    /// </summary>
    public class MauiCapturaFotoService : ICapturaFotoService
    {
        // El servidor valida 2 MB decodificados; el margen evita rozar el límite por el
        // redondeo del tamaño.
        private const int MaximoBytes = 1_900_000;
        private const int MaximoDimension = 1920;
        private const int MinimaDimension = 640;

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

                bytes = await ComprimirAsync(bytes, ct);
                return $"data:image/jpeg;base64,{Convert.ToBase64String(bytes)}";
            }
            catch
            {
                // Permiso denegado, cámara no disponible o cancelación.
                return null;
            }
        }

        /// <summary>
        /// Reduce el JPEG hasta MaximoBytes con la misma escalera de la web: recorte de
        /// dimensiones a 1920px, calidad descendente 0.9 → 0.4 y encogimiento ×0.85 si
        /// aún pesa. Devuelve el original si ya cumple.
        /// </summary>
        private static async Task<byte[]> ComprimirAsync(byte[] originales, CancellationToken ct)
        {
            if (originales.Length <= MaximoBytes)
                return originales;

            return await Task.Run(() =>
            {
                IImage? imagenOriginal = null;
                byte[]? mejor = null;

                try
                {
                    using var fuente = new MemoryStream(originales);
                    imagenOriginal = Microsoft.Maui.Graphics.Platform.PlatformImage.FromStream(fuente);
                    if (imagenOriginal is null)
                        return originales;

                    // 1) Recorte de dimensiones al máximo útil (una foto de 4000px no
                    //    aporta al documento y multiplica el peso). Width/Height son float.
                    var (ancho, alto) = AjustarDimensiones(
                        (int)imagenOriginal.Width, (int)imagenOriginal.Height, MaximoDimension);
                    var candidata = ancho < imagenOriginal.Width || alto < imagenOriginal.Height
                        ? imagenOriginal.Resize((float)ancho, (float)alto, ResizeMode.Fit)
                        : imagenOriginal;

                    // 2) Calidad descendente; si ninguna cumple, encoger y reintentar.
                    var calidad = 0.9f;
                    while (true)
                    {
                        mejor = GuardarJpeg(candidata, calidad);
                        if (mejor.Length <= MaximoBytes || calidad <= 0.4f)
                            break;
                        calidad -= 0.15f;
                    }

                    while (mejor.Length > MaximoBytes
                           && candidata.Width > MinimaDimension
                           && candidata.Height > MinimaDimension)
                    {
                        var (anchoMenor, altoMenor) = AjustarDimensiones(
                            (int)(candidata.Width * 0.85), (int)(candidata.Height * 0.85), MinimaDimension);
                        var reducida = candidata.Resize((float)anchoMenor, (float)altoMenor, ResizeMode.Fit);

                        var guardada = GuardarJpeg(reducida, 0.9f);
                        mejor = mejor.Length <= MaximoBytes && guardada.Length > mejor.Length ? mejor : guardada;
                        candidata.Dispose();
                        candidata = reducida;
                    }

                    // Si ninguna combinación cumplió, devuelve el más chico obtenido:
                    // mejor una foto algo pesada que ninguna.
                    return mejor;
                }
                catch
                {
                    // Sin compresión disponible (plataforma sin renderizador gráfico):
                    // la foto original se manda tal cual y el servidor la rechazará con
                    // el mensaje claro de 2 MB.
                    return originales;
                }
                finally
                {
                    imagenOriginal?.Dispose();
                }
            }, ct);
        }

        private static (int Ancho, int Alto) AjustarDimensiones(int ancho, int alto, int maximo)
        {
            if (ancho <= maximo && alto <= maximo)
                return (ancho, alto);

            var proporcion = (double)ancho / alto;
            if (ancho >= alto)
                return (maximo, Math.Max(1, (int)Math.Round(maximo / proporcion)));
            return (Math.Max(1, (int)Math.Round(maximo * proporcion)), maximo);
        }

        private static byte[] GuardarJpeg(IImage imagen, float calidad)
        {
            using var salida = new MemoryStream();
            imagen.Save(salida, ImageFormat.Jpeg, calidad);
            return salida.ToArray();
        }
    }
}
