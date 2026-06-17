using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class Contrato : TenantEntity
    {
        public Guid PrestamoId { get; set; }
        public Prestamo Prestamo { get; set; } = null!;

        public string NumeroContrato { get; set; } = string.Empty;
        public DateTime FechaFirma { get; set; }
        public string? ContenidoHtml { get; set; }

        public ICollection<FirmaDigital> Firmas { get; set; } = new List<FirmaDigital>();
    }
}
