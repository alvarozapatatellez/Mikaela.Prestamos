#if ANDROID
using Android.Graphics;
using Android.Graphics.Pdf;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Convierte el mapa de bits del ticket en un archivo PDF real (una página) usando la API
    /// nativa Android.Graphics.Pdf.PdfDocument. Sin librerías externas.
    /// </summary>
    internal static class GeneradorTicketPdf
    {
        public static byte[] Generar(Bitmap bitmap)
        {
            using var document = new PdfDocument();
            var pageInfo = new PdfDocument.PageInfo.Builder(bitmap.Width, bitmap.Height, 1).Create();
            var page = document.StartPage(pageInfo);
            page.Canvas.DrawBitmap(bitmap, 0f, 0f, null);
            document.FinishPage(page);

            using var stream = new System.IO.MemoryStream();
            document.WriteTo(stream);
            return stream.ToArray();
        }
    }
}
#endif
