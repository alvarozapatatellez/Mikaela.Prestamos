using System.ComponentModel.DataAnnotations;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    public class SyncQueueItem
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>Visita, Pago, ClienteProspecto, Ruta.</summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>Id local de la entidad a sincronizar.</summary>
        public Guid EntityId { get; set; }

        /// <summary>Create, Update, Delete.</summary>
        public string Operation { get; set; } = "Update";

        /// <summary>Serialización JSON del payload.</summary>
        public string PayloadJson { get; set; } = string.Empty;

        /// <summary>Hash/ETag del servidor para resolución de conflictos.</summary>
        public string? ServerVersion { get; set; }

        /// <summary>Mayor número = mayor prioridad (pagos > visitas > clientes).</summary>
        public int Priority { get; set; }

        public int RetryCount { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastAttemptAt { get; set; }
    }
}
