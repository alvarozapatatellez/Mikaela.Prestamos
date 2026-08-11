using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    /// <summary>
    /// Cierre diario del gestor: cuadre de la jornada (montos y conteos) por gestor y fecha.
    /// Se registra al final del día y permite totalizar cierres mensuales por gestor.
    /// Solo existe un cierre por gestor y fecha (upsert por (TenantId, GestorId, FechaCierre)).
    /// </summary>
    public class CierreDiario : TenantEntity
    {
        public string GestorId { get; set; } = string.Empty;

        /// <summary>Fecha del cierre (solo el día, sin hora).</summary>
        public DateTime FechaCierre { get; set; }

        /// <summary>Total recaudado en la jornada (pagos cobrados).</summary>
        public decimal MontoRecaudado { get; set; }

        /// <summary>Total desembolsado/prestado en la jornada.</summary>
        public decimal MontoPrestado { get; set; }

        /// <summary>Diferencia de caja (monto contado vs recaudado esperado).</summary>
        public decimal Diferencia { get; set; }

        public int CantidadCobros { get; set; }
        public int CantidadGestiones { get; set; }
        public int CantidadSolicitudes { get; set; }
        public int CantidadCaptaciones { get; set; }
        public int CantidadDesembolsos { get; set; }

        public string? Observaciones { get; set; }

        /// <summary>Abierto / Cerrado.</summary>
        public string Estado { get; set; } = "Abierto";
    }
}
