using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>Texto plano del recibo para compartir sin impresora/archivo.</summary>
    internal static class GeneradorTexto
    {
        private const int Ancho = 32;

        public static string Generar(ReciboImpresionDto r)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var linea in ReciboTicketLayout.Compilar(r))
            {
                if (linea.EsSeparador)
                {
                    sb.AppendLine(new string(linea.Caracter, Ancho));
                }
                else if (linea.EsBlanco)
                {
                    sb.AppendLine();
                }
                else if (linea.Centrado)
                {
                    sb.AppendLine(Centrar(linea.Texto));
                }
                else
                {
                    sb.AppendLine(linea.Texto);
                }
            }
            return sb.ToString();
        }

        private static string Centrar(string texto)
        {
            var espacio = Ancho - texto.Length;
            if (espacio <= 0) return texto;
            return new string(' ', espacio / 2) + texto;
        }
    }

    /// <summary>Nombre de archivo seguro para el ticket compartido.</summary>
    internal static class TicketFile
    {
        public static string Name(ReciboImpresionDto r, string extension)
        {
            var numero = (r.NumeroRecibo ?? "recibo").Trim();
            foreach (var c in System.IO.Path.GetInvalidFileNameChars())
                numero = numero.Replace(c, '_');
            if (string.IsNullOrWhiteSpace(numero)) numero = "recibo";
            return $"recibo_{numero}.{extension}";
        }
    }
}
