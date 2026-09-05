#if ANDROID
using Android.Graphics;
using AndroidColor = Android.Graphics.Color;
using AndroidPaint = Android.Graphics.Paint;
using AndroidBitmap = Android.Graphics.Bitmap;
using AndroidCanvas = Android.Graphics.Canvas;
using AndroidRectF = Android.Graphics.RectF;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;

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
            var accent = new AndroidColor(0, 122, 179);
            var ink = new AndroidColor(38, 38, 38);
            var soft = new AndroidColor(232, 244, 252);
            var muted = new AndroidColor(112, 112, 112);

            var pEmpresa = New(Typeface.Default, TypefaceStyle.Bold, 30, ink);
            var pSub = New(Typeface.Default, TypefaceStyle.Normal, 14, muted);
            var pTitle = New(Typeface.Default, TypefaceStyle.Bold, 20, accent);
            var pLabel = New(Typeface.Default, TypefaceStyle.Normal, 14, muted);
            var pValue = New(Typeface.Default, TypefaceStyle.Normal, 15, ink);
            var pMontoLabel = New(Typeface.Default, TypefaceStyle.Bold, 13, muted);
            var pMonto = New(Typeface.Default, TypefaceStyle.Bold, 34, accent);
            var pFooter = New(Typeface.Default, TypefaceStyle.Bold, 14, muted);

            var lineHeight = 26;

            // Estimar altura
            var lineasBody = ContarFilas(r);
            int height = EstimateHeight(r, lineasBody, lineHeight);

            var bitmap = AndroidBitmap.CreateBitmap(W, height, AndroidBitmap.Config.Argb8888);
            var canvas = new AndroidCanvas(bitmap);
            canvas.DrawColor(AndroidColor.White);

            float y = 0;

            // Banda superior del color de marca
            var band = new AndroidPaint { Color = accent };
            canvas.DrawRect(0, 0, W, 16, band);
            y = 34;

            // Encabezado centrado
            DrawCentrado(canvas, r.Empresa, W / 2f, y, pEmpresa);
            y += 26;
            var slogan = !string.IsNullOrWhiteSpace(r.Titulo) ? r.Titulo : "Recibo de pago";
            DrawCentrado(canvas, slogan, W / 2f, y, pSub);
            y += 20;

            DrawRule(canvas, y, ink);
            y += 14;

            // Título central
            DrawCentrado(canvas, "R E C I B O   D E   P A G O", W / 2f, y + 8, pTitle);
            y += 26;

            DrawRule(canvas, y, ink);
            y += 18;

            // Filas superiores
            DrawRow(canvas, "N° recibo", r.NumeroRecibo, y, pLabel, pValue);
            y += lineHeight;
            DrawRow(canvas, "Fecha", r.Fecha.ToString("dd/MM/yyyy HH:mm"), y, pLabel, pValue);
            y += lineHeight;
            if (!string.IsNullOrWhiteSpace(r.ClienteNombre))
            {
                DrawRow(canvas, "Cliente", r.ClienteNombre, y, pLabel, pValue);
                y += lineHeight;
            }
            if (!string.IsNullOrWhiteSpace(r.DocumentoCliente))
            {
                DrawRow(canvas, "Documento", r.DocumentoCliente, y, pLabel, pValue);
                y += lineHeight;
            }
            if (!string.IsNullOrWhiteSpace(r.NumeroCuota))
            {
                DrawRow(canvas, "Cuota", r.NumeroCuota, y, pLabel, pValue);
                y += lineHeight;
            }

            y += 8;

            // Caja del monto
            float boxTop = y;
            float boxHeight = 96;
            var boxPaint = new AndroidPaint { Color = soft };
            canvas.DrawRoundRect(new AndroidRectF(Margin, boxTop, Right, boxTop + boxHeight), 14, 14, boxPaint);
            DrawCentrado(canvas, "MONTO PAGADO", W / 2f, boxTop + 30, pMontoLabel);
            DrawCentrado(canvas, $"{r.MonedaSimbolo}{r.MontoPagado:N2}", W / 2f, boxTop + 74, pMonto);
            y = boxTop + boxHeight + 16;

            DrawRule(canvas, y, ink);
            y += 16;

            // Filas inferiores
            if (!string.IsNullOrWhiteSpace(r.MetodoPago))
            {
                DrawRow(canvas, "Método de pago", r.MetodoPago, y, pLabel, pValue);
                y += lineHeight;
            }
            if (!string.IsNullOrWhiteSpace(r.Banco))
            {
                DrawRow(canvas, "Banco", r.Banco, y, pLabel, pValue);
                y += lineHeight;
            }
            if (!string.IsNullOrWhiteSpace(r.NumeroTransaccion))
            {
                DrawRow(canvas, "Transacción", r.NumeroTransaccion, y, pLabel, pValue);
                y += lineHeight;
            }
            if (r.SaldoPendiente.HasValue)
            {
                DrawRow(canvas, "Saldo pendiente", $"{r.MonedaSimbolo}{r.SaldoPendiente:N2}", y, pLabel, pValue);
                y += lineHeight;
            }
            if (!string.IsNullOrWhiteSpace(r.GestorNombre))
            {
                DrawRow(canvas, "Gestor", r.GestorNombre, y, pLabel, pValue);
                y += lineHeight;
            }

            y += 10;
            DrawRule(canvas, y, ink);
            y += 18;

            DrawCentrado(canvas, "Gracias por su pago", W / 2f, y, pFooter);
            y += 26;
            DrawCentrado(canvas, r.Empresa, W / 2f, y, pSub);
            y += 30;

            // Banda inferior
            canvas.DrawRect(0, height - 16, W, height, band);

            return bitmap;
        }

        private static int ContarFilas(ReciboImpresionDto r)
        {
            int n = 2; // N° recibo + fecha
            if (!string.IsNullOrWhiteSpace(r.ClienteNombre)) n++;
            if (!string.IsNullOrWhiteSpace(r.DocumentoCliente)) n++;
            if (!string.IsNullOrWhiteSpace(r.NumeroCuota)) n++;
            if (!string.IsNullOrWhiteSpace(r.MetodoPago)) n++;
            if (!string.IsNullOrWhiteSpace(r.Banco)) n++;
            if (!string.IsNullOrWhiteSpace(r.NumeroTransaccion)) n++;
            if (r.SaldoPendiente.HasValue) n++;
            if (!string.IsNullOrWhiteSpace(r.GestorNombre)) n++;
            return n;
        }

        private static int EstimateHeight(ReciboImpresionDto r, int lineasBody, int lineHeight)
        {
            // banda + encabezado + título + caja + filas + footer + banda
            return 16 + 34 + 26 + 20 + 14 + 26 + 14 + 18
                + (lineasBody * lineHeight) + 8
                + 96 + 16 + 16
                + 10 + 16 + 18 + 26 + 30 + 16
                + 40;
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

        private static void DrawRow(AndroidCanvas c, string label, string value, float y, AndroidPaint pLabel, AndroidPaint pValue)
        {
            pLabel.TextAlign = AndroidPaint.Align.Left;
            c.DrawText(label, Margin, y, pLabel);
            pValue.TextAlign = AndroidPaint.Align.Right;
            c.DrawText(value, Right, y, pValue);
        }

        private static void DrawRule(AndroidCanvas c, float y, AndroidColor color)
        {
            var p = new AndroidPaint { Color = color, StrokeWidth = 1f, AntiAlias = true };
            c.DrawLine(Margin, y, Right, y, p);
        }
    }
}
#endif