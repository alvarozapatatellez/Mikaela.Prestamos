namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class SimuladorCuotaRequest
    {
        public decimal Monto { get; set; }
        public decimal TasaInteres { get; set; }
        public Guid TipoCuotaId { get; set; }
        public Guid TipoPrestamoId { get; set; }
        public int? Plazo { get; set; }
        public decimal? MontoCuotaDeseado { get; set; }
    }

    public class SimuladorCuotaResponse
    {
        public decimal Monto { get; set; }
        public decimal TasaInteres { get; set; }
        public int Plazo { get; set; }
        public Guid TipoCuotaId { get; set; }
        public string TipoCuotaNombre { get; set; } = string.Empty;
        public Guid TipoPrestamoId { get; set; }
        public string TipoPrestamoNombre { get; set; } = string.Empty;
        public decimal MontoCuota { get; set; }
        public decimal TotalInteres { get; set; }
        public decimal TotalPagado { get; set; }
        public List<SimuladorCuotaItemDto> PlanPagos { get; set; } = new();
    }

    public class SimuladorCuotaItemDto
    {
        public int NumeroCuota { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal Capital { get; set; }
        public decimal Interes { get; set; }
        public decimal SaldoRestante { get; set; }
    }
}
