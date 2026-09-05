using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>Texto plano del recibo para compartir sin impresora/archivo.</summary>
    internal static class GeneradorTexto
    {
        public static string Generar(ReciboImpresionDto r)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(r.Empresa);
            sb.AppendLine(new string('-', 32));
            sb.AppendLine(r.Titulo);
            sb.AppendLine($"N°: {r.NumeroRecibo}");
            sb.AppendLine($"Fecha: {r.Fecha:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 32));
            if (!string.IsNullOrWhiteSpace(r.ClienteNombre)) sb.AppendLine($"Cliente: {r.ClienteNombre}");
            if (!string.IsNullOrWhiteSpace(r.DocumentoCliente)) sb.AppendLine($"Doc: {r.DocumentoCliente}");
            if (!string.IsNullOrWhiteSpace(r.NumeroCuota)) sb.AppendLine($"Cuota: {r.NumeroCuota}");
            sb.AppendLine(new string('-', 32));
            sb.AppendLine($"MONTO: {r.MonedaSimbolo}{r.MontoPagado:N2}");
            if (!string.IsNullOrWhiteSpace(r.MetodoPago)) sb.AppendLine($"Método: {r.MetodoPago}");
            if (!string.IsNullOrWhiteSpace(r.Banco)) sb.AppendLine($"Banco: {r.Banco}");
            if (!string.IsNullOrWhiteSpace(r.NumeroTransaccion)) sb.AppendLine($"Transacción: {r.NumeroTransaccion}");
            if (r.SaldoPendiente.HasValue) sb.AppendLine($"Saldo pendiente: {r.MonedaSimbolo}{r.SaldoPendiente:N2}");
            if (!string.IsNullOrWhiteSpace(r.GestorNombre)) sb.AppendLine($"Gestor: {r.GestorNombre}");
            sb.AppendLine(new string('-', 32));
            return sb.ToString();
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
