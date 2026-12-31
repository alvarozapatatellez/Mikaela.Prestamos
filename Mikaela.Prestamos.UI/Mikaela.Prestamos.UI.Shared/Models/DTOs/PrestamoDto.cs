namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    /// <summary>Resultado de la regeneración masiva de contratos.</summary>
    public class RegenerarContratosResultado
    {
        public int Actualizados { get; set; }
        public int Creados { get; set; }
    }

    public class PrestamoListDto
    {
        public Guid Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string NumeroContrato { get; set; } = string.Empty;
        public Guid ClienteId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string ClienteDocumento { get; set; } = string.Empty;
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
        public string? GestorNombre { get; set; }
        public string? GestionCobranzaEstadoNombre { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>Filtros y paginación para el listado de préstamos.</summary>
    public class PrestamoFiltrosDto
    {
        /// <summary>Coincide con código, nombre del cliente o documento del cliente.</summary>
        public string? Buscar { get; set; }
        public Guid? ClienteId { get; set; }
        public Guid? EstadoId { get; set; }
        public Guid? GestorId { get; set; }
        public int Pagina { get; set; } = 1;
        public int TamanoPagina { get; set; } = 20;
    }

    public class PrestamoListPagedDto
    {
        public List<PrestamoListDto> Items { get; set; } = new();
        public int Pagina { get; set; }
        public int TamanoPagina { get; set; }
        public int TotalRegistros { get; set; }
        public int TotalPaginas { get; set; }
    }

    public class PrestamoDetalleDto
    {
        public Guid Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public Guid SolicitudId { get; set; }
        public Guid ClienteId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string ClienteDocumento { get; set; } = string.Empty;
        public string? ClienteTelefono { get; set; }
        public string? ClienteDireccion { get; set; }
        public Guid TipoPrestamoId { get; set; }
        public string TipoPrestamoNombre { get; set; } = string.Empty;
        public decimal MontoAprobado { get; set; }
        public decimal TasaInteres { get; set; }
        public Guid? TipoCuotaId { get; set; }
        public int? MetodoInteres { get; set; }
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
        public string? GestorNombre { get; set; }
        /// <summary>Días que no se cobra propios del préstamo (JSON ints); null usa el parámetro Cartera.DiasNoCobro.</summary>
        public string? DiasExcluidosJson { get; set; }
        public ContratoDto? Contrato { get; set; }
        public List<PlanPagoDto> PlanPagos { get; set; } = new();
        public bool PlanPagosResumido { get; set; }
        public List<PagoDto> UltimosPagos { get; set; } = new();
        public DateTime CreatedAt { get; set; }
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

    public class ContratoDto
    {
        public Guid Id { get; set; }
        public Guid PrestamoId { get; set; }
        public string NumeroContrato { get; set; } = string.Empty;
        public DateTime FechaFirma { get; set; }
        public string? ContenidoHtml { get; set; }
        public List<FirmaDigitalDto> Firmas { get; set; } = new();
    }

    public class FirmaDigitalDto
    {
        public Guid Id { get; set; }
        public Guid ContratoId { get; set; }
        public string PersonaNombre { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public string? ImagenBase64 { get; set; }
        public string? ImagenObjectKey { get; set; }
        public string? ImagenUrl { get; set; }
        public DateTime FechaFirma { get; set; }
    }

    public class AddFirmaRequest
    {
        public string PersonaNombre { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public string ImagenBase64 { get; set; } = string.Empty;
    }

    public class CrearRefinanciacionRequest
    {
        public decimal MontoSolicitado { get; set; }
        public Guid TipoCuotaId { get; set; }
        public int Plazo { get; set; }
        public decimal TasaInteres { get; set; }
        public Guid MonedaId { get; set; }
        public Guid TipoPrestamoId { get; set; }
        public int? MetodoInteres { get; set; }
    }
}