using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using NetTopologySuite.Geometries;


namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class SolicitudCredito : TenantEntity
    {
        public string CodigoSolicitud { get; set; } = string.Empty;
        public string TipoOperacion { get; set; } = SolicitudCreditoTipoOperacion.Nuevo;

        public Guid? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        public Guid? PrestamoId { get; set; }
        public Prestamo? Prestamo { get; set; }

        public string? NombreSolicitante { get; set; }
        public Guid? TipoDocumentoId { get; set; }
        public TipoDocumento? TipoDocumento { get; set; }
        public string? NumeroDocumento { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? EstadoCivil { get; set; }
        public string? TiempoResidencia { get; set; }

        /// <summary>
        /// Georeferencia del solicitante/cliente. Se captura en el dispositivo del gestor al crear
        /// la solicitud y se copia al Cliente cuando la solicitud se aprueba.
        /// </summary>
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }

        public string? NombreConyugue { get; set; }
        public string? TelefonoConyugue { get; set; }

        public bool TieneNegocio { get; set; }
        public string? NombreNegocio { get; set; }
        public int? AntiguedadNegocioMeses { get; set; }
        public string? DireccionNegocio { get; set; }
        public string? TelefonoNegocio { get; set; }
        public Point? UbicacionNegocio { get; set; }

        public decimal MontoSolicitado { get; set; }
        public Guid TipoCuotaId { get; set; }
        public TipoCuota TipoCuota { get; set; } = null!;
        public int Plazo { get; set; }
        public decimal TasaInteres { get; set; }
        public int? TipoTasa { get; set; }
        public int? MetodoInteres { get; set; }
        public int? FrecuenciaPago { get; set; }
        public string? DiasExcluidosJson { get; set; }
        public string? DiasEspecificosJson { get; set; }
        public Guid MonedaId { get; set; }
        public Moneda Moneda { get; set; } = null!;
        public Guid TipoPrestamoId { get; set; }
        public TipoPrestamo TipoPrestamo { get; set; } = null!;

        public Guid EstadoId { get; set; }
        public EstadoSolicitud Estado { get; set; } = null!;

        public string? GestorId { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? FirmaObjectKey { get; set; }
        public string? FirmaUrl { get; set; }

        public List<BienGarantia> BienesGarantia { get; set; } = new();
        public List<SolicitudDocumento> Documentos { get; set; } = new();

        public decimal? MontoAprobado { get; set; }
        public Guid? TipoCuotaAprobadoId { get; set; }
        public TipoCuota? TipoCuotaAprobado { get; set; }
        public int? PlazoAprobado { get; set; }
        public decimal? TasaInteresAprobada { get; set; }
        public DateTime? FechaAprobacion { get; set; }
        public string? AprobadoPor { get; set; }
        public string? MotivoRechazo { get; set; }
    }
}
