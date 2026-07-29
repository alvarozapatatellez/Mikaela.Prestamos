using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class BienGarantia : BaseEntity
    {
        public Guid SolicitudCreditoId { get; set; }
        public SolicitudCredito SolicitudCredito { get; set; } = null!;
        public int Item { get; set; }
        public string UbicacionGarantia { get; set; } = "Casa";
        public string Descripcion { get; set; } = string.Empty;
        public string? MarcaModelo { get; set; }
        public decimal ValorEstimado { get; set; }
        public string Condicion { get; set; } = "Nuevo";
    }
}
