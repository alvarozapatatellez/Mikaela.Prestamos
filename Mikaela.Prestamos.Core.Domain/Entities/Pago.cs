using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Catalogos;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class Pago : TenantEntity
    {
        public Guid PrestamoId { get; set; }
        public Prestamo Prestamo { get; set; } = null!;

        public Guid? PlanPagoId { get; set; }
        public PlanPago? PlanPago { get; set; }

        public decimal MontoPagado { get; set; }
        public Guid MonedaId { get; set; }
        public Moneda Moneda { get; set; } = null!;
        public DateTime FechaPago { get; set; }

        public Guid MetodoPagoId { get; set; }
        public MetodoPago MetodoPago { get; set; } = null!;

        public string? NumeroTransaccion { get; set; }
        public string? Banco { get; set; }
        public string? EvidenciaUrl { get; set; }
        public string? Notas { get; set; }
        public string UsuarioRegistra { get; set; } = string.Empty;
    }
}
