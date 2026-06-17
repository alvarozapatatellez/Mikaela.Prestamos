using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Catalogos;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class Prestamo : TenantEntity
    {
        public Guid SolicitudId { get; set; }
        public SolicitudPrestamo Solicitud { get; set; } = null!;

        public Guid ClienteId { get; set; }
        public Cliente Cliente { get; set; } = null!;

        public Guid TipoPrestamoId { get; set; }
        public TipoPrestamo TipoPrestamo { get; set; } = null!;

        public decimal MontoAprobado { get; set; }
        public decimal TasaInteres { get; set; }
        public int PlazoMeses { get; set; }
        public DateTime FechaDesembolso { get; set; }
        public Guid MonedaId { get; set; }
        public Moneda Moneda { get; set; } = null!;
        public DateTime FechaVencimiento { get; set; }
        public decimal SaldoPendiente { get; set; }
        public decimal SaldoCapital { get; set; }

        public Guid EstadoId { get; set; }
        public EstadoPrestamo Estado { get; set; } = null!;

        public Contrato? Contrato { get; set; }
        public ICollection<PlanPago> PlanPagos { get; set; } = new List<PlanPago>();
        public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
        public GestionCobranza? GestionCobranza { get; set; }
    }
}
