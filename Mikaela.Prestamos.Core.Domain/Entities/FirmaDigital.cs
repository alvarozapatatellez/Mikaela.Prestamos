using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class FirmaDigital : TenantEntity
    {
        public Guid ContratoId { get; set; }
        public Contrato Contrato { get; set; } = null!;

        public string PersonaNombre { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public string ImagenBase64 { get; set; } = string.Empty;
        public string? ImagenObjectKey { get; set; }
        public string? ImagenUrl { get; set; }
        public DateTime FechaFirma { get; set; } = DateTime.UtcNow;
    }
}
