namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class ReciboPagoModeloDto
    {
        public string EmpresaNombre { get; set; } = string.Empty;
        public string EmpresaSlogan { get; set; } = string.Empty;
        public string NumeroRecibo { get; set; } = string.Empty;
        public string NumeroContrato { get; set; } = string.Empty;
        public string CodigoPrestamo { get; set; } = string.Empty;
        public string TipoPrestamoNombre { get; set; } = string.Empty;

        public string ClienteNombre { get; set; } = string.Empty;
        public string ClienteCedula { get; set; } = string.Empty;
        public string ClienteDireccion { get; set; } = string.Empty;

        public string MonedaSimbolo { get; set; } = "C$";
        public decimal MontoPagado { get; set; }
        public DateTime FechaPago { get; set; }
        public DateTime FechaEmision { get; set; }
        public string MetodoPagoNombre { get; set; } = string.Empty;
        public string? NumeroTransaccion { get; set; }
        public string? Banco { get; set; }
        public string? Notas { get; set; }
        public string UsuarioRegistra { get; set; } = string.Empty;

        public int? NumeroCuota { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal CapitalCuota { get; set; }
        public decimal InteresCuota { get; set; }
        public string? CuotaEstado { get; set; }

        public decimal SaldoPendiente { get; set; }
        public bool EsAnulado { get; set; }
        public string? MotivoAnulacion { get; set; }
        public DateTime? FechaAnulacion { get; set; }
        public string? UsuarioAnula { get; set; }

        public List<ReciboPagoItemDto> Distribucion { get; set; } = [];
    }

    public class ReciboPagoItemDto
    {
        public int NumeroCuota { get; set; }
        public decimal MontoAplicado { get; set; }
        public string EstadoAnterior { get; set; } = string.Empty;
        public string EstadoNuevo { get; set; } = string.Empty;
    }
}
