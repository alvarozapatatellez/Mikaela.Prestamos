using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Catalogos;


namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class Prestamo : TenantEntity
    {
        public string Codigo { get; set; } = string.Empty;

        public Guid? SolicitudId { get; set; }
        public SolicitudPrestamo? Solicitud { get; set; }

        public Guid? SolicitudCreditoId { get; set; }
        public SolicitudCredito? SolicitudCredito { get; set; }

        public Guid? PrestamoAnteriorId { get; set; }
        public Prestamo? PrestamoAnterior { get; set; }

        public Guid ClienteId { get; set; }
        public Cliente Cliente { get; set; } = null!;

        public Guid TipoPrestamoId { get; set; }
        public TipoPrestamo TipoPrestamo { get; set; } = null!;

        public Guid? TipoCuotaId { get; set; }
        public TipoCuota? TipoCuota { get; set; }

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

        public string? GestorId { get; set; }

        /// <summary>
        /// Días de la semana en que no se cobra (JSON de ints DayOfWeek, 0=Domingo..6=Sábado).
        /// Configuración propia del préstamo; cuando es null el plan usa el parámetro
        /// general Cartera.DiasNoCobro. Solo afecta la generación/recalculo del plan:
        /// el pago se puede recibir cualquier día.
        /// </summary>
        public string? DiasExcluidosJson { get; set; }

        public Contrato? Contrato { get; set; }
        public ICollection<PlanPago> PlanPagos { get; set; } = new List<PlanPago>();
        public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
        public GestionCobranza? GestionCobranza { get; set; }
    }
}
