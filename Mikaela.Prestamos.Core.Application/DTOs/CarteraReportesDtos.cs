namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class CarteraPorEstadoDto
    {
        public string Estado { get; set; } = string.Empty;
        public int CantidadPrestamos { get; set; }
        public decimal Capital { get; set; }
        public decimal SaldoPendiente { get; set; }
    }

    public class MoraRangoDto
    {
        public string Rango { get; set; } = string.Empty;
        public int DiasDesde { get; set; }
        public int? DiasHasta { get; set; }
        public int CantidadCuotas { get; set; }
        public decimal MontoCuotas { get; set; }
        public int CantidadPrestamos { get; set; }
    }

    public class DesembolsoPagoPeriodoDto
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string Periodo { get; set; } = string.Empty;
        public decimal Desembolsado { get; set; }
        public int CantidadDesembolsos { get; set; }
        public decimal Recaudado { get; set; }
        public int CantidadPagos { get; set; }
    }

    public class VencimientoRangoItemDto
    {
        public string Clave { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int DiasDesde { get; set; }
        public int? DiasHasta { get; set; }
        public decimal Monto { get; set; }
        public int CantidadCuotas { get; set; }
    }

    public class VencimientoClienteDto
    {
        public Guid ClienteId { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public decimal SaldoPendiente { get; set; }
        public List<VencimientoRangoItemDto> Rangos { get; set; } = [];
    }

    public class VencimientoCarteraReporteDto
    {
        public List<VencimientoRangoItemDto> DefinicionRangos { get; set; } = [];
        public List<VencimientoClienteDto> Clientes { get; set; } = [];
    }

    public class RankingGestorDto
    {
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public decimal Recaudado { get; set; }
        public int CantidadCobros { get; set; }
        public int CantidadGestiones { get; set; }
        public decimal CarteraAsignada { get; set; }
        public decimal CarteraEnMora { get; set; }
        public decimal PorcentajeMora { get; set; }
    }

    public class CarteraPorGestorDto
    {
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public int CantidadClientes { get; set; }
        public int CantidadPrestamos { get; set; }
        public decimal Capital { get; set; }
        public decimal SaldoPendiente { get; set; }
        public int CantidadCuotasVencidas { get; set; }
        public decimal MontoVencido { get; set; }
    }

    public class CarteraReportesFiltrosDto
    {
        public DateOnly? FechaDesde { get; set; }
        public DateOnly? FechaHasta { get; set; }
        public int DiasDesdeMora { get; set; } = 1;
    }

    /// <summary>Fila de "Cobranza Diaria": cuota que vence en el día X y lo que pasó ese día.</summary>
    public class CobranzaDiariaDto
    {
        public string? GestorId { get; set; }
        public string GestorNombre { get; set; } = string.Empty;
        public Guid PrestamoId { get; set; }
        public string PrestamoCodigo { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;
        public string ClienteDocumento { get; set; } = string.Empty;
        public int NumeroCuota { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal MontoPrestamo { get; set; }
        public decimal SaldoPendiente { get; set; }
        public string EstadoPago { get; set; } = "Por cobrar";
        public decimal? MontoPagadoDia { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public DateTime? FechaProgramada { get; set; }
        public bool TocaPagoHoy { get; set; }
        public DateTime? FechaPrestamo { get; set; }
        public int CuotasVencidas { get; set; }
        public decimal MontoVencido { get; set; }
    }
}
