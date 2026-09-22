namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class SolicitudDocumentoDto
    {
        public Guid Id { get; set; }
        public Guid SolicitudCreditoId { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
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
