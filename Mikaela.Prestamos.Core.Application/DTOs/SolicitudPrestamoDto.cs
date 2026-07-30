namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class SolicitudPrestamoDto
    {
        public Guid Id { get; set; }
        public Guid ClienteId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string ClienteDocumento { get; set; } = string.Empty;
        public Guid TipoPrestamoId { get; set; }
        public string TipoPrestamoNombre { get; set; } = string.Empty;
        public decimal MontoSolicitado { get; set; }
        public int PlazoMeses { get; set; }
        public decimal TasaInteres { get; set; }
        public string? Descripcion { get; set; }
        public Guid EstadoId { get; set; }
        public string EstadoNombre { get; set; } = string.Empty;
        public Guid MonedaId { get; set; }
        public string MonedaCodigo { get; set; } = string.Empty;
        public string MonedaSimbolo { get; set; } = string.Empty;
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public string? GestorId { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateSolicitudRequest
    {
        public Guid ClienteId { get; set; }
        public Guid TipoPrestamoId { get; set; }
        public decimal MontoSolicitado { get; set; }
        public int PlazoMeses { get; set; }
        public decimal TasaInteres { get; set; }
        public string? Descripcion { get; set; }
        public Guid MonedaId { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
    }

    public class UpdateSolicitudRequest
    {
        public Guid? TipoPrestamoId { get; set; }
        public decimal? MontoSolicitado { get; set; }
        public int? PlazoMeses { get; set; }
        public decimal? TasaInteres { get; set; }
        public string? Descripcion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
    }

    public class RejectSolicitudRequest
    {
        public string? Motivo { get; set; }
    }

    public class AprobarSolicitudRequest
    {
        public decimal MontoAprobado { get; set; }
        public decimal TasaInteres { get; set; }
        public int PlazoMeses { get; set; }
        public DateTime FechaDesembolso { get; set; }
        public string? NumeroContrato { get; set; }
        public Guid MonedaId { get; set; }
    }

    public class PlanPagoDto
    {
        public int NumeroCuota { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal Capital { get; set; }
        public decimal Interes { get; set; }
        public decimal SaldoRestante { get; set; }
        public Guid EstadoCuotaId { get; set; }
        public string EstadoCuotaNombre { get; set; } = string.Empty;
    }

    public class PrestamoResultDto
    {
        public Guid Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public Guid SolicitudId { get; set; }
        public Guid ClienteId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public Guid TipoPrestamoId { get; set; }
        public string TipoPrestamoNombre { get; set; } = string.Empty;
        public decimal MontoAprobado { get; set; }
        public decimal TasaInteres { get; set; }
        public int PlazoMeses { get; set; }
        public DateTime FechaDesembolso { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal SaldoPendiente { get; set; }
        public decimal SaldoCapital { get; set; }
        public Guid EstadoId { get; set; }
        public string EstadoNombre { get; set; } = string.Empty;
        public Guid MonedaId { get; set; }
        public string MonedaCodigo { get; set; } = string.Empty;
        public string MonedaSimbolo { get; set; } = string.Empty;
        public string? GestorId { get; set; }
        public List<PlanPagoDto> PlanPagos { get; set; } = [];
        public string? MensajeAdvertencia { get; set; }
    }
}
