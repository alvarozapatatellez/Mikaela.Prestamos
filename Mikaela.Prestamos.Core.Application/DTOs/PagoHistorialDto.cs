namespace Mikaela.Prestamos.Core.Application.DTOs
{
    /// <summary>
    /// Un pago realizado sobre el plan de pago, en el alcance de un gestor.
    /// El gestor no puede leer "prestamos" ni "pagos" (Pagos.Read es de admin);
    /// este DTO es lo unico que necesita para ver el historico de sus clientes:
    /// que pago, cuando se pago, que cuota del plan cubrio y que saldo quedo en ese momento.
    /// </summary>
    public class PagoHistorialDto
    {
        public Guid PagoId { get; set; }
        public string NumeroRecibo { get; set; } = string.Empty;
        public Guid PrestamoId { get; set; }
        public string CodigoPrestamo { get; set; } = string.Empty;
        public Guid ClienteId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string ClienteDocumento { get; set; } = string.Empty;
        public DateTime FechaPago { get; set; }
        public decimal MontoPagado { get; set; }
        public string MetodoPagoNombre { get; set; } = string.Empty;
        public bool Anulado { get; set; }
        public string UsuarioRegistra { get; set; } = string.Empty;
        public List<PagoCuotaHistorialDto> Cuotas { get; set; } = [];
    }

    /// <summary>Cuota del plan que un pago cubrio, con su saldo inmediatamente despues del pago.</summary>
    public class PagoCuotaHistorialDto
    {
        public int NumeroCuota { get; set; }
        public DateTime FechaProgramada { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal MontoAplicado { get; set; }
        public string EstadoNuevo { get; set; } = string.Empty;

        /// <summary>
        /// Saldo que le quedo a la cuota justo despues de aplicar el pago. Sale de
        /// PagoCuota.SaldoRestanteAnterior (saldo antes del pago) menos el monto aplicado:
        /// cero para una cuota que se saldo, el residuo para una parcial.
        /// </summary>
        public decimal SaldoCuotaDespuesDelPago { get; set; }
    }
}