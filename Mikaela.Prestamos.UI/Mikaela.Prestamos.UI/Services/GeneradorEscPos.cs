using System.Text;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Genera los bytes ESC/POS de un recibo de pago para impresoras térmicas de 80 mm.
    /// Codificación ASCII para máxima compatibilidad con impresoras ESC/POS.
    /// </summary>
    public static class GeneradorEscPos
    {
        private const int AnchoColumnas = 32; // ~32 chars por línea en 80mm a fuente normal

        // Comandos ESC/POS
        private static readonly byte[] Init = { 0x1B, 0x40 };
        private static readonly byte[] AlinearCentro = { 0x1B, 0x61, 0x01 };
        private static readonly byte[] AlinearIzquierda = { 0x1B, 0x61, 0x00 };
        private static readonly byte[] AlinearDerecha = { 0x1B, 0x61, 0x02 };
        private static readonly byte[] NegritaOn = { 0x1B, 0x45, 0x01 };
        private static readonly byte[] NegritaOff = { 0x1B, 0x45, 0x00 };
        private static readonly byte[] FuenteNormal = { 0x1B, 0x4D, 0x00 };
        private static readonly byte[] FuenteGrande = { 0x1D, 0x21, 0x11 };
        private static readonly byte[] FuenteReset = { 0x1D, 0x21, 0x00 };
        private static readonly byte[] LineasSaltar = { 0x1B, 0x64, 0x02 };
        private static readonly byte[] Corte = { 0x1D, 0x56, 0x42, 0x00 };

        private static readonly Encoding Codificacion = Encoding.ASCII;

        public static byte[] GenerarRecibo(ReciboImpresionDto r)
        {
            using var ms = new MemoryStream();
            ms.Write(Init, 0, Init.Length);

            // Cabecera: empresa centrada
            Centro(ms, r.Empresa, negrita: true, grande: true);
            Linea(ms, r.Titulo, negrita: true);
            Linea(ms, new string('-', AnchoColumnas - 6));

            // Número de recibo
            Centro(ms, $"Recibo N. {r.NumeroRecibo}", negrita: true);
            Linea(ms, $"Fecha: {r.Fecha:dd/MM/yyyy HH:mm}");
            Linea(ms, new string('-', AnchoColumnas - 6));

            // Cliente
            if (!string.IsNullOrWhiteSpace(r.ClienteNombre))
                Linea(ms, $"Cliente: {r.ClienteNombre}");
            if (!string.IsNullOrWhiteSpace(r.DocumentoCliente))
                Linea(ms, $"Documento: {r.DocumentoCliente}");
            if (!string.IsNullOrWhiteSpace(r.NumeroCuota))
                Linea(ms, $"Cuota: {r.NumeroCuota}");
            Linea(ms, new string('-', AnchoColumnas - 6));

            // Monto (destacado)
            string monto = $"{r.MontoPagado:N2} {r.MonedaSimbolo}";
            var (izqM, derM) = DividirLinea("Monto pagado:", monto);
            AlinearIzquierdaBytes(ms);
            Texto(ms, izqM, negrita: true);
            FuenteGrandeBytes(ms);
            Texto(ms, derM, negrita: true);
            FuenteResetBytes(ms);
            Linea(ms, "");

            if (r.SaldoPendiente.HasValue)
                Linea(ms, FormatoFila("Saldo pendiente:", $"{r.SaldoPendiente.Value:N2} {r.MonedaSimbolo}"));
            if (!string.IsNullOrWhiteSpace(r.MetodoPago))
                Linea(ms, $"Método de pago: {r.MetodoPago}");
            if (!string.IsNullOrWhiteSpace(r.NumeroTransaccion))
                Linea(ms, $"Transacción: {r.NumeroTransaccion}");
            if (!string.IsNullOrWhiteSpace(r.Banco))
                Linea(ms, $"Banco: {r.Banco}");
            Linea(ms, new string('-', AnchoColumnas - 6));

            // Cierre
            if (!string.IsNullOrWhiteSpace(r.GestorNombre))
                Linea(ms, $"Atendido por: {r.GestorNombre}");
            Linea(ms, "");
            Centro(ms, "¡Gracias por su pago!", negrita: false);
            Linea(ms, "");

            ms.Write(LineasSaltar, 0, LineasSaltar.Length);
            ms.Write(Corte, 0, Corte.Length);
            return ms.ToArray();
        }

        private static void Centro(Stream ms, string texto, bool negrita = false, bool grande = false)
        {
            ms.Write(AlinearCentro, 0, AlinearCentro.Length);
            if (grande) ms.Write(FuenteGrande, 0, FuenteGrande.Length);
            if (negrita) ms.Write(NegritaOn, 0, NegritaOn.Length);
            var bytes = Codificacion.GetBytes(texto);
            ms.Write(bytes, 0, bytes.Length);
            ms.Write(NegritaOff, 0, NegritaOff.Length);
            if (grande) ms.Write(FuenteReset, 0, FuenteReset.Length);
            ms.WriteByte(0x0A);
        }

        private static void Linea(Stream ms, string texto, bool negrita = false)
        {
            AlinearIzquierdaBytes(ms);
            Texto(ms, texto, negrita);
            ms.WriteByte(0x0A);
        }

        private static void Texto(Stream ms, string texto, bool negrita = false)
        {
            if (negrita) ms.Write(NegritaOn, 0, NegritaOn.Length);
            var bytes = Codificacion.GetBytes(texto);
            ms.Write(bytes, 0, bytes.Length);
            if (negrita) ms.Write(NegritaOff, 0, NegritaOff.Length);
        }

        private static void AlinearIzquierdaBytes(Stream ms) => ms.Write(AlinearIzquierda, 0, AlinearIzquierda.Length);
        private static void FuenteGrandeBytes(Stream ms) => ms.Write(FuenteGrande, 0, FuenteGrande.Length);
        private static void FuenteResetBytes(Stream ms) => ms.Write(FuenteReset, 0, FuenteReset.Length);

        /// <summary>Reparte dos columnas en una línea respetando el ancho de impresión.</summary>
        private static (string izquierda, string derecha) DividirLinea(string izq, string der)
        {
            var espacio = AnchoColumnas - izq.Length - der.Length;
            if (espacio < 1) espacio = 1;
            return (izq, izq + new string(' ', espacio) + der);
        }

        private static string FormatoFila(string etiqueta, string valor) =>
            DividirLinea(etiqueta, valor).izquierda;
    }
}
