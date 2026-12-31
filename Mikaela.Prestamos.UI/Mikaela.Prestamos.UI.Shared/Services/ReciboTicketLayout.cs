using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Define las líneas del ticket de recibo de pago en el formato acordado con el cliente.
    /// Lo consumen el generador ESC/POS de MAUI, el de texto, el de imagen y la vista Razor
    /// (MAUI y Web) para que imprimir, compartir y ver el recibo produzcan exactamente el
    /// mismo contenido.
    /// </summary>
    public static class ReciboTicketLayout
    {
        private const int Ancho = 32;

        public static List<Linea> Compilar(ReciboImpresionDto r)
        {
            var lineas = new List<Linea>();

            Agregar(false, r.Empresa, negrita: true, centrado: true);
            if (!string.IsNullOrWhiteSpace(r.TelefonoEmpresa))
                Agregar(false, r.TelefonoEmpresa!, centrado: true);
            Agregar(true, string.Empty);

            if (r.Anulado)
            {
                AgregarMarca("*** ANULADO ***");
                if (r.FechaAnulacion.HasValue)
                    Agregar(false, $"Anulado el: {FechaHora(r.FechaAnulacion.Value)}", centrado: true);
                if (!string.IsNullOrWhiteSpace(r.UsuarioAnula))
                    Agregar(false, $"Por: {Ajustar(r.UsuarioAnula!)}", centrado: true);
                if (!string.IsNullOrWhiteSpace(r.MotivoAnulacion))
                    Agregar(false, $"Motivo: {Ajustar(r.MotivoAnulacion!)}");
                Agregar(true, string.Empty);
            }

            Agregar(false, $"Recibo {r.NumeroRecibo}", negrita: true);
            Agregar(false, $"Fecha y hora: {FechaHora(r.Fecha)}");
            if (!string.IsNullOrWhiteSpace(r.ClienteNombre))
                Agregar(false, $"Cliente: {r.ClienteNombre}");
            if (!string.IsNullOrWhiteSpace(r.NumeroPrestamo))
                Agregar(false, $"Préstamo: {r.NumeroPrestamo}");
            if (r.FechaDesembolsoPrestamo.HasValue)
                Agregar(false, $"Fecha préstamo: {r.FechaDesembolsoPrestamo:dd/MM/yyyy}");
            if (r.FechaVencimientoPrestamo.HasValue)
                Agregar(false, $"Vence el: {r.FechaVencimientoPrestamo:dd/MM/yyyy}");
            if (r.CuotaDelDia.HasValue)
                Agregar(false, $"Cuota del día: {Moneda(r.CuotaDelDia)}");
            Agregar(false, $"Monto atrasado: {Moneda(r.MontoAtrasado)}");
            Agregar(false, $"Días mora: {(r.DiasMora ?? 0)}");
            AgregarSeparador('_');
            // Solo cuando hay algo pendiente se imprime el total: en al día sin atraso
            // la línea no aporta y un total nulo se vería como 0.
            if (r.TotalAPagar.HasValue)
                Agregar(false, $"Total, a pagar: {Moneda(r.TotalAPagar)}", negrita: true);
            AgregarSeparador('_');
            Agregar(false, $"Monto cancelación: {Moneda(r.MontoCancelacion)}", negrita: true);
            AgregarSeparador('_');
            Agregar(false, $"Total cobrado: {Moneda(r.MontoPagado)}", negrita: true);
            if (!string.IsNullOrWhiteSpace(r.Concepto))
                Agregar(false, $"Concepto: {r.Concepto}");
            Agregar(false, $"Saldo anterior: {Moneda(r.SaldoAnterior)}");
            Agregar(false, $"Nuevo saldo: {Moneda(r.NuevoSaldo)}");
            if (r.FechaProximaCuota.HasValue)
                Agregar(false, $"Fecha próxima cuota: {r.FechaProximaCuota:dd/MM/yyyy}");
            Agregar(true, string.Empty);
            AgregarSeparador('-');
            if (!string.IsNullOrWhiteSpace(r.GestorNombre))
                Agregar(false, $"Gestor: {r.GestorNombre}");

            return lineas;

            void Agregar(bool esBlanco, string texto, bool negrita = false, bool centrado = false)
                => lineas.Add(new Linea(esBlanco, texto, negrita, centrado, EsSeparador: false, Caracter: ' '));

            void AgregarMarca(string texto)
                => lineas.Add(new Linea(EsBlanco: false, Texto: texto, Negrita: true, Centrado: true, EsSeparador: false, Caracter: ' ', Destacado: true));

            void AgregarSeparador(char caracter)
                => lineas.Add(new Linea(EsBlanco: false, Texto: new string(caracter, Ancho), Negrita: false, Centrado: false, EsSeparador: true, Caracter: caracter));
        }

        /// <summary>
        /// Recorta una línea para que quepa en la anchura del ticket (las impresoras térmicas
        /// no generan salto de línea automático).
        /// </summary>
        private static string Ajustar(string texto)
        {
            if (texto.Length <= Ancho) return texto;
            return texto[..(Ancho - 1)] + "…";
        }

        private static string Moneda(decimal? valor)
        {
            var v = valor ?? 0m;
            return v == Math.Floor(v) ? v.ToString("N0") : v.ToString("N2");
        }

        private static string FechaHora(DateTime fecha)
        {
            var hora = fecha.Hour % 12;
            if (hora == 0) hora = 12;
            var ampm = fecha.Hour < 12 ? "am" : "pm";
            return $"{fecha:dd/MM/yyyy} {hora}:{fecha:mm}{ampm}";
        }

        public readonly record struct Linea(bool EsBlanco, string Texto, bool Negrita, bool Centrado, bool EsSeparador, char Caracter, bool Destacado = false);
    }
}