namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class PagoDto
    {
        public Guid Id { get; set; }
        public Guid PrestamoId { get; set; }
        public Guid? PlanPagoId { get; set; }
        public int? NumeroCuota { get; set; }
        public decimal MontoPagado { get; set; }
        public Guid MonedaId { get; set; }
        public string MonedaCodigo { get; set; } = string.Empty;
        public string MonedaSimbolo { get; set; } = string.Empty;
        public DateTime FechaPago { get; set; }
        public Guid MetodoPagoId { get; set; }
        public string MetodoPagoNombre { get; set; } = string.Empty;
        public string? NumeroTransaccion { get; set; }
        public string? Banco { get; set; }
        public string? EvidenciaObjectKey { get; set; }
        public string? EvidenciaUrl { get; set; }
        public string? Notas { get; set; }
        public string UsuarioRegistra { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string NumeroRecibo { get; set; } = string.Empty;
        public bool Anulado { get; set; }
        public DateTime? FechaAnulacion { get; set; }
        public string? UsuarioAnula { get; set; }
        public string? MotivoAnulacion { get; set; }
    }

    public class CreatePagoRequest
    {
        public Guid PrestamoId { get; set; }
        public decimal MontoPagado { get; set; }
        public Guid MonedaId { get; set; }
        public DateTime FechaPago { get; set; }
        public Guid MetodoPagoId { get; set; }
        public string? NumeroTransaccion { get; set; }
        public string? Banco { get; set; }
        public string? EvidenciaBase64 { get; set; }
        public string? EvidenciaUrl { get; set; }
        public string? Notas { get; set; }
        public Guid? AgendaGestionId { get; set; }
    }

    public class PagoResultDto
    {
        public PagoDto? Pago { get; set; }
        public decimal NuevoSaldoPendiente { get; set; }
        public decimal NuevoSaldoCapital { get; set; }
        public List<CuotaImpactadaDto> CuotasImpactadas { get; set; } = new();
    }

    public class CuotaImpactadaDto
    {
        public Guid PlanPagoId { get; set; }
        public int NumeroCuota { get; set; }
        public string EstadoAnterior { get; set; } = string.Empty;
        public string EstadoNuevo { get; set; } = string.Empty;
    }

    public class AnularPagoRequest
    {
        public string Motivo { get; set; } = string.Empty;
    }

    public class AnularPagoResultDto
    {
        public PagoDto? Pago { get; set; }
        public decimal NuevoSaldoPendiente { get; set; }
        public decimal NuevoSaldoCapital { get; set; }
        public List<CuotaImpactadaDto> CuotasReversadas { get; set; } = new();
    }

    public class ReciboPagoResultDto
    {
        public string NumeroRecibo { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string ContenidoHtml { get; set; } = string.Empty;
    }

    /// <summary>Pago del historico del gestor (rutasvisita/pagos-realizados).</summary>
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
        public decimal MontoPrestamo { get; set; }
        public decimal MontoPagado { get; set; }
        public string MetodoPagoNombre { get; set; } = string.Empty;
        public bool Anulado { get; set; }
        public decimal DebidoEnPago { get; set; }
        public decimal MontoAplicadoEnPago { get; set; }
        public decimal SaldoAntesDelPago { get; set; }
        public decimal SaldoDespuesDelPago { get; set; }
        public List<PagoCuotaHistorialDto> Cuotas { get; set; } = new();
    }

    /// <summary>Cuota cubierta por un pago del historico del gestor.</summary>
    public class PagoCuotaHistorialDto
    {
        public int NumeroCuota { get; set; }
        public DateTime FechaProgramada { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal MontoAplicado { get; set; }
        public string EstadoNuevo { get; set; } = string.Empty;
        public decimal SaldoCuotaDespuesDelPago { get; set; }
    }
}