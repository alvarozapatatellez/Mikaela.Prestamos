using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Catalogos;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class PlanPago : TenantEntity
    {
        public Guid PrestamoId { get; set; }
        public Prestamo Prestamo { get; set; } = null!;

        public int NumeroCuota { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal Capital { get; set; }
        public decimal Interes { get; set; }
        public decimal? SaldoRestante { get; set; }

        public Guid EstadoCuotaId { get; set; }
        public EstadoCuota EstadoCuota { get; set; } = null!;
    }
}
