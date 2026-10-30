namespace Mikaela.Prestamos.Core.Application.DTOs
{
    /// <summary>
    /// Un pago realizado sobre el plan de pago, en el alcance de un gestor.
    /// El gestor no puede leer "prestamos" ni "pagos" (Pagos.Read es de admin);
    /// este DTO es lo unico que necesita para ver el historico de sus clientes:
    /// que pago, cuando se pago, que cuota del plan cubrio y como se movio el saldo.
    ///
    /// SaldoAntesDelPago y SaldoDespuesDelPago reconstruyen la corrida del prestamo
    /// (se calculan con el historico COMPLETO, no con el rango filtrado), de modo que
    /// una fecha de corte solo oculta pagos, nunca altera el saldo de los mostrados.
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

        /// <summary>Monto aprobado del prestamo (lo que pidio el cliente).</summary>
        public decimal MontoPrestamo { get; set; }
        public decimal MontoPagado { get; set; }
        public string MetodoPagoNombre { get; set; } = string.Empty;
        public bool Anulado { get; set; }

        /// <summary>Monto que se debia de las cuotas cubiertas justo antes del pago (suma de SaldoRestanteAnterior).</summary>
        public decimal DebidoEnPago { get; set; }

        /// <summary>Suma de lo aplicado a las cuotas en este pago (0 si el pago fue anulado).</summary>
        public decimal MontoAplicadoEnPago { get; set; }

        /// <summary>Saldo pendiente del prestamo justo antes de este pago (corrida reconstruida).</summary>
        public decimal SaldoAntesDelPago { get; set; }

        /// <summary>Saldo pendiente del prestamo justo despues de este pago (corrida reconstruida).</summary>
        public decimal SaldoDespuesDelPago { get; set; }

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