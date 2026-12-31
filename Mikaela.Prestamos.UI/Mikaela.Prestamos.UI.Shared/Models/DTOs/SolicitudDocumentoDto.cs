namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class SolicitudDocumentoDto
    {
        public Guid Id { get; set; }
        public Guid SolicitudCreditoId { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        /// <summary>Clave del archivo en file storage; el contenido completo no viene al leer.</summary>
        public string? ObjectKey { get; set; }
        public string? PublicUrl { get; set; }
        public string? Base64Contenido { get; set; }
        public long TamanioBytes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class SubirSolicitudDocumentoRequest
    {
        public string Tipo { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public string Base64Contenido { get; set; } = string.Empty;
    }
}
