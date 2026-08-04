using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class Notificacion : TenantEntity
    {
        public string AuthUserId { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
        public string? EntidadId { get; set; }
        public bool Leida { get; set; }
        public DateTime? FechaLectura { get; set; }
    }
}
