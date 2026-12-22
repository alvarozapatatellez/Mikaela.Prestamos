namespace Mikaela.Prestamos.Core.Application.DTOs
{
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
        public List<PrestamoListDto> Items { get; set; } = [];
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
        public string ClienteTelefono { get; set; } = string.Empty;
        public string ClienteDireccion { get; set; } = string.Empty;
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
        /// <summary>Días que no se cobra propios del préstamo (JSON ints); null usa el parámetro Cartera.DiasNoCobro.</summary>
        public string? DiasExcluidosJson { get; set; }
        public ContratoDto? Contrato { get; set; }
        public List<PlanPagoDto> PlanPagos { get; set; } = [];
        public bool PlanPagosResumido { get; set; }
        public List<PagoDto> UltimosPagos { get; set; } = [];
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Cuerpo opcional del recálculo del plan de pago.
    /// - DiasExcluidos presente (aunque sea vacía): se guarda como valor propio del
    ///   préstamo y recalcula con ella.
    /// - LimpiarDiasPropios: borra el valor propio y recalcula con la precedencia
    ///   solicitud → parámetro Cartera.DiasNoCobro.
    /// - Nada: recalcula con la precedencia préstamo → solicitud → parámetro.
    /// </summary>
    public class RecalcularPlanRequest
    {
        public List<int>? DiasExcluidos { get; set; }
        public bool LimpiarDiasPropios { get; set; }
    }

    public class ContratoDto
    {
        public Guid Id { get; set; }
        public Guid PrestamoId { get; set; }
        public string NumeroContrato { get; set; } = string.Empty;
        public DateTime FechaFirma { get; set; }
        public string? ContenidoHtml { get; set; }
        public List<FirmaDigitalDto> Firmas { get; set; } = [];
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
