using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class PagoCuota : TenantEntity
    {
        public Guid PagoId { get; set; }
        public Pago Pago { get; set; } = null!;

        public Guid PlanPagoId { get; set; }
        public PlanPago? PlanPago { get; set; }

        public int NumeroCuota { get; set; }
        public decimal MontoAplicado { get; set; }
        public string EstadoAnterior { get; set; } = string.Empty;
        public string EstadoNuevo { get; set; } = string.Empty;
        public decimal? SaldoRestanteAnterior { get; set; }
    }
}
