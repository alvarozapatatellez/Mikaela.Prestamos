using System.Text;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Genera los bytes ESC/POS de un recibo de pago para impresoras térmicas de 80 mm.
    /// Usa la estructura común de <see cref="ReciboTicketLayout"/> para emitir exactamente el
    /// mismo contenido que las vistas de texto y de imagen. Codificación ASCII con
    /// normalización de acentos para máxima compatibilidad con impresoras ESC/POS.
    /// </summary>
    public static class GeneradorEscPos
    {
        private const int AnchoColumnas = 32; // ~32 chars por línea en 80mm a fuente normal

        // Comandos ESC/POS
        private static readonly byte[] Init = { 0x1B, 0x40 };
        private static readonly byte[] AlinearCentro = { 0x1B, 0x61, 0x01 };
        private static readonly byte[] AlinearIzquierda = { 0x1B, 0x61, 0x00 };
        private static readonly byte[] NegritaOn = { 0x1B, 0x45, 0x01 };
        private static readonly byte[] NegritaOff = { 0x1B, 0x45, 0x00 };
        private static readonly byte[] LineasSaltar = { 0x1B, 0x64, 0x02 };
        private static readonly byte[] Corte = { 0x1D, 0x56, 0x42, 0x00 };

        private static readonly Encoding Codificacion = Encoding.ASCII;

        public static byte[] GenerarRecibo(ReciboImpresionDto r)
        {
            using var ms = new MemoryStream();
            ms.Write(Init, 0, Init.Length);

            foreach (var linea in ReciboTicketLayout.Compilar(r))
            {
                if (linea.EsSeparador)
                {
                    Linea(ms, new string(linea.Caracter, AnchoColumnas));
                }
                else if (linea.EsBlanco)
                {
                    ms.WriteByte(0x0A);
                }
                else if (linea.Centrado)
                {
                    Centro(ms, linea.Texto, linea.Negrita);
                }
                else
                {
                    Linea(ms, linea.Texto, linea.Negrita);
                }
            }

            ms.Write(LineasSaltar, 0, LineasSaltar.Length);
            ms.Write(Corte, 0, Corte.Length);
            return ms.ToArray();
        }

        private static void Centro(Stream ms, string texto, bool negrita)
        {
            ms.Write(AlinearCentro, 0, AlinearCentro.Length);
            Texto(ms, texto, negrita);
            ms.WriteByte(0x0A);
        }

        private static void Linea(Stream ms, string texto, bool negrita = false)
        {
            AlinearIzquierdaBytes(ms);
            Texto(ms, texto, negrita);
            ms.WriteByte(0x0A);
        }

        private static void Texto(Stream ms, string texto, bool negrita)
        {
            if (negrita) ms.Write(NegritaOn, 0, NegritaOn.Length);
            var bytes = Codificacion.GetBytes(NormalizarAscii(texto));
            ms.Write(bytes, 0, bytes.Length);
            if (negrita) ms.Write(NegritaOff, 0, NegritaOff.Length);
        }

        private static void AlinearIzquierdaBytes(Stream ms) => ms.Write(AlinearIzquierda, 0, AlinearIzquierda.Length);

        /// <summary>Reemplaza acentos y caracteres no ASCII para no depender de la página de códigos de la impresora.</summary>
        private static string NormalizarAscii(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return texto;
            var sb = new StringBuilder(texto.Length);
            foreach (var c in texto)
            {
                sb.Append(c switch
                {
                    'á' => 'a', 'é' => 'e', 'í' => 'i', 'ó' => 'o', 'ú' => 'u',
                    'Á' => 'A', 'É' => 'E', 'Í' => 'I', 'Ó' => 'O', 'Ú' => 'U',
                    'ñ' => 'n', 'Ñ' => 'N', 'ü' => 'u', 'Ü' => 'U',
                    _ when c > 127 => '?',
                    _ => c,
                });
            }
            return sb.ToString();
        }
    }
}