using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class TipoCambio : TenantEntity
    {
        public Guid MonedaOrigenId { get; set; }
        public Moneda MonedaOrigen { get; set; } = null!;
        public Guid MonedaDestinoId { get; set; }
        public Moneda MonedaDestino { get; set; } = null!;
        public decimal Tasa { get; set; }
        public DateOnly FechaInicio { get; set; }
        public DateOnly? FechaFin { get; set; }
    }
}
