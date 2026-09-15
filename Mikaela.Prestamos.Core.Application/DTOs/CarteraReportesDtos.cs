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
}
