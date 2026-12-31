using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using Mikaela.Prestamos.UI.Shared.Helpers;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Lectura de imágenes de documento con compresión automática, para todos los puntos
    /// que cargan fotos (cédulas, evidencia de visitas, garantías, actividades): el
    /// servidor valida 2 MB decodificados y el navegador entrega archivos de 3-8 MB.
    ///
    /// Misma escalera que la web usa en la solicitud (compressImageToSize): recortar a
    /// 1920px, bajar calidad y encoger hasta 640px, objetivo <= 1.9 MB. Si no logra
    /// reducir, lanza un error claro para que el usuario elija otra foto.
    /// </summary>
    public static class ImagenDocumento
    {
        /// <summary>Límite del servidor sobre el tamaño decodificado.</summary>
        public const int LimiteBytes = 2_000_000;

        /// <summary>Objetivo con margen para no rozar el límite.</summary>
        private const int ObjetivoBytes = 1_900_000;

        /// <summary>Techo de lectura del archivo: fotos grandes deben poder entrarse para comprimirlas.</summary>
        private const long LecturaMaxima = 25 * 1024 * 1024;

        public static async Task<string> LeerComprimidaAsync(IJSRuntime js, IBrowserFile file, string etiqueta)
        {
            await using var stream = file.OpenReadStream(LecturaMaxima);
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var bytes = ms.ToArray();

            var tipo = string.IsNullOrWhiteSpace(file.ContentType) ? "image/jpeg" : file.ContentType;
            var dataUri = $"data:{tipo};base64,{Convert.ToBase64String(bytes)}";

            if (bytes.Length <= LimiteBytes)
                return dataUri;

            // Compresión con la misma utilería JS de la solicitud.
            var resultado = await js.InvokeAsync<CompressedImageResult?>(
                "appInterop.compressImageToSize",
                dataUri,
                ObjetivoBytes,
                new { maxWidth = 1920, maxHeight = 1920, mimeType = "image/jpeg", minQuality = 0.3, minDimension = 640 });

            if (resultado is null || string.IsNullOrWhiteSpace(resultado.Base64))
                throw new InvalidOperationException(
                    $"No se pudo comprimir la imagen de '{etiqueta}'. Probá con una foto más liviana.");

            if (resultado.Size > LimiteBytes)
                throw new InvalidOperationException(
                    $"No fue posible reducir la imagen de '{etiqueta}' por debajo de 2 MB (quedó en {FormatearBytes(resultado.Size)}). Probá con otra foto.");

            return $"data:image/jpeg;base64,{resultado.Base64}";
        }

        public static string FormatearBytes(long bytes)
        {
            const long kb = 1024;
            const long mb = 1024 * 1024;
            if (bytes >= mb) return $"{bytes / (double)mb:F2} MB";
            if (bytes >= kb) return $"{bytes / (double)kb:F2} KB";
            return $"{bytes} B";
        }
    }
}
