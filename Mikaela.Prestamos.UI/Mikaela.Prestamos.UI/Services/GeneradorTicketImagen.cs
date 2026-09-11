#if ANDROID
using Android.Graphics;
using AndroidColor = Android.Graphics.Color;
using AndroidPaint = Android.Graphics.Paint;
using AndroidBitmap = Android.Graphics.Bitmap;
using AndroidCanvas = Android.Graphics.Canvas;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Dibuja un ticket de recibo estilizado (formato tipo comprobante) en un mapa de bits PNG.
    /// No depende de librerías externas: usa solo el Canvas/Paint nativo de Android.
    /// </summary>
    internal static class GeneradorTicketImagen
    {
        private const int W = 720;
        private const int Margin = 44;
        private const int Right = W - Margin;

        public static AndroidBitmap Generar(ReciboImpresionDto r)
        {
            var ink = new AndroidColor(38, 38, 38);
            var accent = new AndroidColor(0, 122, 179);
            var muted = new AndroidColor(112, 112, 112);

            var pCentro = New(Typeface.Default, TypefaceStyle.Bold, 28, ink);
            var pTexto = New(Typeface.Default, TypefaceStyle.Normal, 16, ink);
            var pResaltado = New(Typeface.Default, TypefaceStyle.Bold, 17, ink);
            var pSub = New(Typeface.Default, TypefaceStyle.Normal, 16, muted);

            var lineas = ReciboTicketLayout.Compilar(r);

            // Altura dinámica según el contenido
            float y = 40;
            foreach (var linea in lineas)
            {
                if (linea.EsSeparador) y += 12;
                else if (linea.EsBlanco) y += 14;
                else y += 30;
            }
            int height = (int)y + 16 + 16;

            var bitmap = AndroidBitmap.CreateBitmap(W, height, AndroidBitmap.Config.Argb8888);
            var canvas = new AndroidCanvas(bitmap);
            canvas.DrawColor(AndroidColor.White);

            var band = new AndroidPaint { Color = accent };
            canvas.DrawRect(0, 0, W, 16, band);
            canvas.DrawRect(0, height - 16, W, height, band);

            y = 40;
            foreach (var linea in lineas)
            {
                if (linea.EsSeparador)
                {
                    DrawRule(canvas, y, ink);
                    y += 12;
                    continue;
                }
                if (linea.EsBlanco)
                {
                    y += 14;
                    continue;
                }
                if (linea.Centrado)
                {
                    DrawCentrado(canvas, linea.Texto, W / 2f, y, linea.Negrita ? pCentro : pSub);
                }
                else
                {
                    var p = linea.Negrita ? pResaltado : pTexto;
                    p.TextAlign = AndroidPaint.Align.Left;
                    canvas.DrawText(linea.Texto, Margin, y, p);
                }
                y += 30;
            }

            return bitmap;
        }

        private static AndroidPaint New(Typeface facetype, TypefaceStyle style, float size, AndroidColor color)
        {
            var p = new AndroidPaint { TextSize = size, Color = color, AntiAlias = true };
            p.SetTypeface(Typeface.Create(facetype, style));
            return p;
        }

        private static void DrawCentrado(AndroidCanvas c, string texto, float cx, float y, AndroidPaint p)
        {
            p.TextAlign = AndroidPaint.Align.Center;
            c.DrawText(texto, cx, y, p);
        }

        private static void DrawRule(AndroidCanvas c, float y, AndroidColor color)
        {
            var p = new AndroidPaint { Color = color, StrokeWidth = 2f, AntiAlias = true };
            c.DrawLine(Margin, y, Right, y, p);
        }
    }
}
#endif