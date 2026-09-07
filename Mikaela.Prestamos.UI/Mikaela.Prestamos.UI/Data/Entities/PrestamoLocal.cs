using System.ComponentModel.DataAnnotations;
using Mikaela.Prestamos.UI.Services;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    /// <summary>
    /// Snapshot local del detalle de un préstamo (corte del plan de pagos) para que los
    /// estados de cartera y el modal de detalle funcionen sin conexión en la ruta del gestor.
    /// </summary>
    public class PrestamoLocal : ILocalEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>Id del préstamo en el servidor (identificador estable entre sincronizaciones).</summary>
        public Guid ServerPrestamoId { get; set; }

        public string Codigo { get; set; } = string.Empty;
        public Guid ClienteId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string ClienteDocumento { get; set; } = string.Empty;
        public string? ClienteTelefono { get; set; }
        public string? ClienteDireccion { get; set; }
        public string TipoPrestamoNombre { get; set; } = string.Empty;

        public DateTime FechaDesembolso { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal SaldoPendiente { get; set; }
        public decimal SaldoCapital { get; set; }
        public string EstadoNombre { get; set; } = string.Empty;
        public string MonedaSimbolo { get; set; } = string.Empty;

        public List<CuotaPrestamoLocal> Cuotas { get; set; } = new();

        public bool IsSynced { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}