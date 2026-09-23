namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    /// <summary>Datos estructurados para imprimir un recibo de pago en impresora térmica (ESC/POS).</summary>
    public class ReciboImpresionDto
    {
        public string Empresa { get; set; } = string.Empty;
        public string? TelefonoEmpresa { get; set; }
        public string Titulo { get; set; } = "RECIBO DE PAGO";
        public string NumeroRecibo { get; set; } = string.Empty;
        public string? NumeroPrestamo { get; set; }
        public DateTime? FechaDesembolsoPrestamo { get; set; }
        public DateTime? FechaVencimientoPrestamo { get; set; }
        public DateTime Fecha { get; set; } = DateTime.Now;
        public string? ClienteNombre { get; set; }
        public string? DocumentoCliente { get; set; }
        public decimal MontoPagado { get; set; }
        public string MonedaSimbolo { get; set; } = "C$";
        public string? MetodoPago { get; set; }
        public string? NumeroTransaccion { get; set; }
        public string? Banco { get; set; }
        public decimal? SaldoPendiente { get; set; }
        public string? GestorNombre { get; set; }
        public string? NumeroCuota { get; set; }
        public decimal? CuotaDelDia { get; set; }
        public decimal? MontoAtrasado { get; set; }
        public int? DiasMora { get; set; }
        public decimal? TotalAPagar { get; set; }
        public decimal? MontoCancelacion { get; set; }
        public string? Concepto { get; set; }
        public decimal? SaldoAnterior { get; set; }
        public decimal? NuevoSaldo { get; set; }
        public DateTime? FechaProximaCuota { get; set; }
        public bool Anulado { get; set; }
        public DateTime? FechaAnulacion { get; set; }
        public string? UsuarioAnula { get; set; }
        public string? MotivoAnulacion { get; set; }
    }

    /// <summary>Impresora Bluetooth emparejada que puede usarse para imprimir recibos.</summary>
    public class DispositivoBluetoothDto
    {
        public string Nombre { get; set; } = string.Empty;
        public string Mac { get; set; } = string.Empty;
    }

    public class ResultadoImpresion
    {
        public bool Exitoso { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public string? Dispositivo { get; set; }
    }

    /// <summary>Opción de impresora para mostrar en el selector de diálogo.</summary>
    public class ImpresoraOpcion
    {
        public string Nombre { get; set; } = string.Empty;
        public string Mac { get; set; } = string.Empty;

        public ImpresoraOpcion() { }
        public ImpresoraOpcion(string nombre, string mac)
        {
            Nombre = nombre;
            Mac = mac;
        }
    }
}
