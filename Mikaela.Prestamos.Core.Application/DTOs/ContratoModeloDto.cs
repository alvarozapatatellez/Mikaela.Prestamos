namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class ContratoModeloDto
    {
        public string EmpresaNombre { get; set; } = string.Empty;
        public string EmpresaSlogan { get; set; } = string.Empty;
        public AcreedorContratoDto Acreedor { get; set; } = new();
        public ClienteContratoDto Cliente { get; set; } = new();
        public CreditoContratoDto Credito { get; set; } = new();
        public GarantiaContratoDto Garantia { get; set; } = new();
        public CierreContratoDto Cierre { get; set; } = new();
        public bool EsRenovacion { get; set; }
        public string? ContratoAnteriorNumero { get; set; }
        public decimal? SaldoAnterior { get; set; }
    }

    public class AcreedorContratoDto
    {
        public string Representante { get; set; } = string.Empty;
        public string Cedula { get; set; } = string.Empty;
        public string Domicilio { get; set; } = string.Empty;
    }

    public class ClienteContratoDto
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string EstadoCivil { get; set; } = string.Empty;
        public string ProfesionOficio { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
    }

    public class CreditoContratoDto
    {
        public decimal MontoCordobas { get; set; }
        public decimal TasaInteresMensual { get; set; }
        public decimal TasaMoratoria { get; set; }
        public decimal MontoCuota { get; set; }
        public int PlazoDiasOSemanas { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFinalizacion { get; set; }
        public string TipoCuota { get; set; } = string.Empty;
    }

    public class GarantiaContratoDto
    {
        public bool EsCasaHabitacion { get; set; }
        public bool EsNegocioLocal { get; set; }
        public List<GarantiaItemContratoDto> Items { get; set; } = new();
        public decimal SumaTotalEstimada { get; set; }
    }

    public class GarantiaItemContratoDto
    {
        public int ItemNumero { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public string MarcaModelo { get; set; } = string.Empty;
        public decimal ValorEstimado { get; set; }
        public bool EsNuevo { get; set; }
        public bool EsUsado { get; set; }
    }

    public class CierreContratoDto
    {
        public string Ciudad { get; set; } = string.Empty;
        public DateTime FechaContrato { get; set; }
    }
}
