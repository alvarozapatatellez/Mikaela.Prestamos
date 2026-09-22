namespace Mikaela.Prestamos.Core.Application.DTOs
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

    public class AnularPagoRequest
    {
        public string Motivo { get; set; } = string.Empty;
    }

    public class AnularPagoResultDto
    {
        public PagoDto Pago { get; set; } = null!;
        public decimal NuevoSaldoPendiente { get; set; }
        public decimal NuevoSaldoCapital { get; set; }
        public List<CuotaImpactadaDto> CuotasReversadas { get; set; } = [];
    }

    public class ReciboPagoResultDto
    {
        public string NumeroRecibo { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string ContenidoHtml { get; set; } = string.Empty;
    }

    public class PagoResultDto
    {
        public PagoDto Pago { get; set; } = null!;
        public decimal NuevoSaldoPendiente { get; set; }
        public decimal NuevoSaldoCapital { get; set; }
        public List<CuotaImpactadaDto> CuotasImpactadas { get; set; } = [];
    }

    public class CuotaImpactadaDto
    {
        public Guid PlanPagoId { get; set; }
        public int NumeroCuota { get; set; }
        public string EstadoAnterior { get; set; } = string.Empty;
        public string EstadoNuevo { get; set; } = string.Empty;
    }
}
