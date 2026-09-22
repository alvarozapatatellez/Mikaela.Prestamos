using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class SolicitudDocumento : TenantEntity
    {
        public Guid SolicitudCreditoId { get; set; }
        public SolicitudCredito SolicitudCredito { get; set; } = null!;

        /// <summary>
        /// Tipo de documento adjunto, ej: CedulaFrontal, CedulaPosterior, Selfie, ComprobanteDomicilio.
        /// </summary>
        public string Tipo { get; set; } = string.Empty;

        public string NombreArchivo { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public string Base64Contenido { get; set; } = string.Empty;
        public long TamanioBytes { get; set; }

        /// <summary>
        /// Object key dentro del bucket de Garage S3.
        /// </summary>
        public string? ObjectKey { get; set; }

        /// <summary>
        /// URL pública del archivo en Garage S3.
        /// </summary>
        public string? PublicUrl { get; set; }
    }
}
