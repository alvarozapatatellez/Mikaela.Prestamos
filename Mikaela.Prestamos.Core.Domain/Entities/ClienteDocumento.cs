using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    /// <summary>
    /// Documento personal del cliente (cedula, selfie, ...) con su archivo en Garage.
    /// La relacion es directa con el cliente: la cedula capturada en una solicitud
    /// queda disponible SIEMPRE para ese cliente, aunque la solicitud o el prestamo
    /// que la originaron cambien o desaparezcan.
    /// </summary>
    public class ClienteDocumento : TenantEntity
    {
        public Guid ClienteId { get; set; }
        public Cliente Cliente { get; set; } = null!;

        /// <summary>
        /// Tipo de documento personal, ej: CedulaFrontal, CedulaPosterior, Selfie.
        /// </summary>
        public string Tipo { get; set; } = string.Empty;

        public string NombreArchivo { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long TamanioBytes { get; set; }

        /// <summary>
        /// Object key dentro del bucket de Garage S3.
        /// </summary>
        public string? ObjectKey { get; set; }

        /// <summary>
        /// URL publica del archivo en Garage S3.
        /// </summary>
        public string? PublicUrl { get; set; }

        /// <summary>
        /// Solicitud de credito donde se capturo el documento, si aplica.
        /// </summary>
        public Guid? SolicitudCreditoId { get; set; }
    }
}
