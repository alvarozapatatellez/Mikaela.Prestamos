namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class DashboardDto
    {
        public int TotalClientes { get; set; }
        public int ClientesActivos { get; set; }
        public int PrestamosActivos { get; set; }
        public int PrestamosEnMora { get; set; }
        public int PrestamosFinalizadosConSaldo { get; set; }
        public decimal CarteraFinalizadosConSaldo { get; set; }
        public int SolicitudesPendientes { get; set; }
        public decimal TotalCartera { get; set; }
        public decimal CarteraEnMora { get; set; }
        public decimal PagosDelMes { get; set; }
        public int PagosDelMesCount { get; set; }
        public List<DesembolsoMensualDto> DesembolsosUltimosMeses { get; set; } = [];
        public List<DistribucionEstadoDto> DistribucionCartera { get; set; } = [];
        public List<SolicitudRecienteDto> UltimasSolicitudes { get; set; } = [];
        public List<PagoRecienteDto> UltimosPagos { get; set; } = [];
        public List<MoraAlertDto> MoraAlertas { get; set; } = [];
        public List<CuotaProximaMoraDto> CuotasProximasMora { get; set; } = [];
        public int GestionesDelDia { get; set; }
        public int DesembolsosPendientes { get; set; }
        public List<GestionRecienteDto> GestionesRecientes { get; set; } = [];
    }

    public class GestionRecienteDto
    {
        public Guid Id { get; set; }
        public string PrestamoCodigo { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string TipoGestion { get; set; } = string.Empty;
        public string Gestor { get; set; } = string.Empty;
        public DateTime FechaGestion { get; set; }
        public string? Resultado { get; set; }
    }

    public class DesembolsoMensualDto
    {
        public string Mes { get; set; } = string.Empty;
        public int Anio { get; set; }
        public int MesNumero { get; set; }
        public decimal Monto { get; set; }
    }

    public class DistribucionEstadoDto
    {
        public string Estado { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal MontoTotal { get; set; }
    }

    public class SolicitudRecienteDto
    {
        public Guid Id { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public string Estado { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
    }

    public class PagoRecienteDto
    {
        public Guid Id { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public DateTime FechaPago { get; set; }
    }

    public class MoraAlertDto
    {
        public Guid PrestamoId { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public decimal SaldoPendiente { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public int DiasVencido { get; set; }
    }

    public class CuotaProximaMoraDto
    {
        public Guid PrestamoId { get; set; }
        public string PrestamoCodigo { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string Gestor { get; set; } = string.Empty;
        public int NumeroCuota { get; set; }
        public decimal MontoCuota { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public int DiasVencido { get; set; }
        public int DiasParaMora { get; set; }
        public DateTime FechaEntradaMora { get; set; }
    }
}
