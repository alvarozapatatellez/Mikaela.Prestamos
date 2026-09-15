using System.Text;
using Microsoft.JSInterop;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public static class ReporteExportHelper
    {
        public static async Task ExportarCsvAsync(IJSRuntime js, string filename, string csv)
        {
            var bom = Encoding.UTF8.GetPreamble();
            var csvBytes = Encoding.UTF8.GetBytes(csv);
            var fullBytes = new byte[bom.Length + csvBytes.Length];
            Buffer.BlockCopy(bom, 0, fullBytes, 0, bom.Length);
            Buffer.BlockCopy(csvBytes, 0, fullBytes, bom.Length, csvBytes.Length);
            var base64 = Convert.ToBase64String(fullBytes);
            await js.InvokeVoidAsync("downloadFile", filename, base64);
        }

        public static async Task ExportarPdfAsync(IJSRuntime js, string titulo, string htmlBody)
        {
            await js.InvokeVoidAsync("printHtml", titulo, htmlBody);
        }

        public static string EscapeHtml(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&#39;");
        }

        public static string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        public static string TextoMoneda(decimal value) => value.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);
    }
}