using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class CondicionFiscal : TenantEntity
    {
        public string Nombre { get; set; } = string.Empty;
        public decimal TasaPorcentaje { get; set; }
        public DateOnly? AplicaDesde { get; set; }
        public DateOnly? AplicaHasta { get; set; }
    }
}
