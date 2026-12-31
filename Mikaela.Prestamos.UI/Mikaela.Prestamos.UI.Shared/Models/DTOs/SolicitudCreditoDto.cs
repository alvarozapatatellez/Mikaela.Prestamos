namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class SolicitudCreditoDto
    {
        public Guid Id { get; set; }
        public string CodigoSolicitud { get; set; } = string.Empty;
        public string TipoOperacion { get; set; } = string.Empty;

        public Guid? ClienteId { get; set; }
        public string? ClienteNombre { get; set; }
        public string? ClienteDocumento { get; set; }

        public Guid? PrestamoId { get; set; }
        public string? PrestamoCodigo { get; set; }

        public string? NombreSolicitante { get; set; }
        public Guid? TipoDocumentoId { get; set; }
        public string? TipoDocumentoNombre { get; set; }
        public string? NumeroDocumento { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? EstadoCivil { get; set; }
        public string? TiempoResidencia { get; set; }

        public double? Latitud { get; set; }
        public double? Longitud { get; set; }

        public string? NombreConyugue { get; set; }
        public string? TelefonoConyugue { get; set; }

        public bool TieneNegocio { get; set; }
        public string? NombreNegocio { get; set; }
        public int? AntiguedadNegocioMeses { get; set; }
        public string? DireccionNegocio { get; set; }
        public string? TelefonoNegocio { get; set; }
        public double? LatitudNegocio { get; set; }
        public double? LongitudNegocio { get; set; }

        public bool EsAsalariado { get; set; }
        public string? Empleador { get; set; }
        public string? Puesto { get; set; }
        public int? AntiguedadEmpleoMeses { get; set; }
        public decimal? SalarioMensual { get; set; }
        public string? TelefonoEmpleo { get; set; }
        public int? DiaCobro { get; set; }

        public decimal MontoSolicitado { get; set; }
        public Guid TipoCuotaId { get; set; }
        public string TipoCuotaNombre { get; set; } = string.Empty;
        public int Plazo { get; set; }
        public decimal TasaInteres { get; set; }
        public int? TipoTasa { get; set; }
        public int? MetodoInteres { get; set; }
        public int? FrecuenciaPago { get; set; }
        public string? DiasExcluidosJson { get; set; }
        public string? DiasEspecificosJson { get; set; }
        public DateTime? FechaInicioEstimada { get; set; }
        public Guid MonedaId { get; set; }
        public string MonedaCodigo { get; set; } = string.Empty;
        public string MonedaSimbolo { get; set; } = string.Empty;
        public Guid TipoPrestamoId { get; set; }
        public string TipoPrestamoNombre { get; set; } = string.Empty;

        public Guid EstadoId { get; set; }
        public string EstadoNombre { get; set; } = string.Empty;

        public string? GestorId { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? FirmaObjectKey { get; set; }
        public string? FirmaUrl { get; set; }

        public List<BienGarantiaDto> BienesGarantia { get; set; } = new();
        public List<SolicitudDocumentoDto> Documentos { get; set; } = new();
        public decimal TotalBienesGarantia => BienesGarantia.Sum(b => b.ValorEstimado);

        public decimal? MontoAprobado { get; set; }
        public Guid? TipoCuotaAprobadoId { get; set; }
        public string? TipoCuotaAprobadoNombre { get; set; }
        public int? PlazoAprobado { get; set; }
        public decimal? TasaInteresAprobada { get; set; }
        public DateTime? FechaAprobacion { get; set; }
        public string? AprobadoPor { get; set; }
        public string? MotivoRechazo { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class CreateSolicitudCreditoRequest
    {
        public string? TipoOperacion { get; set; }
        public Guid? ClienteId { get; set; }
        public Guid? PrestamoId { get; set; }

        public string? NombreSolicitante { get; set; }
        public Guid? TipoDocumentoId { get; set; }
        public string? NumeroDocumento { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? EstadoCivil { get; set; }
        public string? TiempoResidencia { get; set; }

        public double? Latitud { get; set; }
        public double? Longitud { get; set; }

        public string? NombreConyugue { get; set; }
        public string? TelefonoConyugue { get; set; }

        public bool TieneNegocio { get; set; }
        public string? NombreNegocio { get; set; }
        public int? AntiguedadNegocioMeses { get; set; }
        public string? DireccionNegocio { get; set; }
        public string? TelefonoNegocio { get; set; }
        public double? LatitudNegocio { get; set; }
        public double? LongitudNegocio { get; set; }

        public bool EsAsalariado { get; set; }
        public string? Empleador { get; set; }
        public string? Puesto { get; set; }
        public int? AntiguedadEmpleoMeses { get; set; }
        public decimal? SalarioMensual { get; set; }
        public string? TelefonoEmpleo { get; set; }
        public int? DiaCobro { get; set; }

        public decimal MontoSolicitado { get; set; }
        public Guid TipoCuotaId { get; set; }
        public int Plazo { get; set; }
        public decimal TasaInteres { get; set; }
        public int? TipoTasa { get; set; }
        public int? MetodoInteres { get; set; }
        public int? FrecuenciaPago { get; set; }
        public string? DiasExcluidosJson { get; set; }
        public string? DiasEspecificosJson { get; set; }
        public DateTime? FechaInicioEstimada { get; set; }
        public Guid MonedaId { get; set; }
        public Guid TipoPrestamoId { get; set; }

        public string? GestorId { get; set; }
        public string? FirmaBase64 { get; set; }

        public List<BienGarantiaDto> BienesGarantia { get; set; } = new();
        public List<SolicitudDocumentoDto> Documentos { get; set; } = new();
    }

    public class UpdateSolicitudCreditoRequest
    {
        public string? TipoOperacion { get; set; }
        public Guid? ClienteId { get; set; }
        public Guid? PrestamoId { get; set; }

        public string? NombreSolicitante { get; set; }
        public Guid? TipoDocumentoId { get; set; }
        public string? NumeroDocumento { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? EstadoCivil { get; set; }
        public string? TiempoResidencia { get; set; }

        public double? Latitud { get; set; }
        public double? Longitud { get; set; }

        public string? NombreConyugue { get; set; }
        public string? TelefonoConyugue { get; set; }

        public bool? TieneNegocio { get; set; }
        public string? NombreNegocio { get; set; }
        public int? AntiguedadNegocioMeses { get; set; }
        public string? DireccionNegocio { get; set; }
        public string? TelefonoNegocio { get; set; }
        public double? LatitudNegocio { get; set; }
        public double? LongitudNegocio { get; set; }

        public bool? EsAsalariado { get; set; }
        public string? Empleador { get; set; }
        public string? Puesto { get; set; }
        public int? AntiguedadEmpleoMeses { get; set; }
        public decimal? SalarioMensual { get; set; }
        public string? TelefonoEmpleo { get; set; }
        public int? DiaCobro { get; set; }

        public decimal? MontoSolicitado { get; set; }
        public Guid? TipoCuotaId { get; set; }
        public int? Plazo { get; set; }
        public decimal? TasaInteres { get; set; }
        public int? TipoTasa { get; set; }
        public int? MetodoInteres { get; set; }
        public int? FrecuenciaPago { get; set; }
        public string? DiasExcluidosJson { get; set; }
        public string? DiasEspecificosJson { get; set; }
        public DateTime? FechaInicioEstimada { get; set; }
        public Guid? MonedaId { get; set; }
        public Guid? TipoPrestamoId { get; set; }

        public string? GestorId { get; set; }
        public string? FirmaBase64 { get; set; }

        public List<BienGarantiaDto>? BienesGarantia { get; set; }
        public List<SolicitudDocumentoDto>? Documentos { get; set; }
    }

    public class AprobarSolicitudCreditoRequest
    {
        public decimal MontoAprobado { get; set; }
        public Guid TipoCuotaAprobadoId { get; set; }
        public int PlazoAprobado { get; set; }
        public decimal TasaInteresAprobada { get; set; }
        public DateTime FechaDesembolso { get; set; }
        public string? NumeroContrato { get; set; }
    }

    public class RejectSolicitudCreditoRequest
    {
        public string? Motivo { get; set; }
    }

    public class BienGarantiaDto
    {
        public Guid? Id { get; set; }
        public int Item { get; set; }
        public string UbicacionGarantia { get; set; } = "Casa";
        public string Descripcion { get; set; } = string.Empty;
        public string? MarcaModelo { get; set; }
        public decimal ValorEstimado { get; set; }
        public string Condicion { get; set; } = "Nuevo";
    }

    public class SolicitudCreditoLocalResumenDto
    {
        public Guid Id { get; set; }
        public Guid? ServerSolicitudId { get; set; }
        public string? CodigoSolicitud { get; set; }
        public string? ClienteNombre { get; set; }
        public string? ClienteDocumento { get; set; }
        public decimal MontoSolicitado { get; set; }
        public string MonedaCodigo { get; set; } = string.Empty;
        public string MonedaSimbolo { get; set; } = "C$";
        public int Plazo { get; set; }
        public string Estado { get; set; } = "Pendiente";
        public bool IsSynced { get; set; }
        public string? ErrorSync { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class SolicitudCreditoLocalDetalleDto : SolicitudCreditoDto
    {
        public string EstadoLocal { get; set; } = "Pendiente";
        public bool IsSynced { get; set; }
        public string? ErrorSync { get; set; }
    }
}
