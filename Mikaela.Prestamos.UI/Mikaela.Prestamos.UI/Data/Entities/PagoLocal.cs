using System.ComponentModel.DataAnnotations;
using Mikaela.Prestamos.UI.Services;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    public class PagoLocal : ILocalEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>Id del Pago en el servidor (null hasta sincronizar).</summary>
        public Guid? ServerPagoId { get; set; }

        public Guid? VisitaLocalId { get; set; }
        public VisitaLocal? Visita { get; set; }

        public Guid PrestamoId { get; set; }
        public string? PrestamoCodigo { get; set; }

        public decimal MontoPagado { get; set; }
        public Guid MonedaId { get; set; }
        public string? MonedaCodigo { get; set; }
        public DateTime FechaPago { get; set; }
        public Guid MetodoPagoId { get; set; }
        public string? MetodoPagoNombre { get; set; }

        /// <summary>Referencia de idempotencia para evitar doble cobro al sincronizar.</summary>
        public string IdempotencyKey { get; set; } = string.Empty;
        public string? NumeroRecibo { get; set; }
        public string? NumeroTransaccion { get; set; }
        public string? Banco { get; set; }
        public string? Notas { get; set; }

        public bool IsSynced { get; set; }
        public string? SyncHash { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
