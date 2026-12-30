using System.ComponentModel.DataAnnotations;
using Mikaela.Prestamos.UI.Services;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    /// <summary>
    /// Solicitud de crédito creada por el gestor en el dispositivo. Persiste offline y se
    /// sincroniza (push) como SolicitudCredito al servidor cuando hay conexión.
    /// </summary>
    public class SolicitudCreditoLocal : ILocalEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>Id de la solicitud en el servidor una vez sincronizada.</summary>
        public Guid? ServerSolicitudId { get; set; }

        /// <summary>Código asignado por el servidor al sincronizar.</summary>
        public string? CodigoSolicitud { get; set; }

        public string TipoOperacion { get; set; } = "Nuevo";
        public Guid? ClienteId { get; set; }
        public string? ClienteNombre { get; set; }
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
        public string? TipoCuotaNombre { get; set; }
        public int Plazo { get; set; }
        public decimal TasaInteres { get; set; }
        public int? TipoTasa { get; set; }
        public int? MetodoInteres { get; set; }
        public int? FrecuenciaPago { get; set; }
        public string? DiasExcluidosJson { get; set; }
        public string? DiasEspecificosJson { get; set; }

        /// <summary>Fecha estimada del primer pago definida por el gestor (plan de referencia).</summary>
        public DateTime? FechaInicioEstimada { get; set; }

        public Guid MonedaId { get; set; }
        public string? MonedaCodigo { get; set; }
        public string? MonedaSimbolo { get; set; }
        public Guid TipoPrestamoId { get; set; }
        public string? TipoPrestamoNombre { get; set; }

        public string? GestorId { get; set; }
        public string? FirmaBase64 { get; set; }

        public string? BienesGarantiaJson { get; set; }
        public string? DocumentosJson { get; set; }

        /// <summary>Pendiente, Sincronizado, Error.</summary>
        public string Estado { get; set; } = "Pendiente";

        public bool IsSynced { get; set; }
        public string? SyncHash { get; set; }
        public string? ErrorSync { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
