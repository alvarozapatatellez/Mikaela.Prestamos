using System.ComponentModel.DataAnnotations;
using Mikaela.Prestamos.UI.Services;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    public class RutaLocal : ILocalEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>Id de la RutaVisita en el servidor (null hasta sincronizar).</summary>
        public Guid? ServerRutaId { get; set; }

        public string Nombre { get; set; } = string.Empty;
        public DateOnly Fecha { get; set; }
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;

        /// <summary>Programada, EnCurso, Completada, Cancelada.</summary>
        public string EstadoRutaNombre { get; set; } = "Programada";

        public bool EsRutaCobroAutomatica { get; set; }

        public bool IsSynced { get; set; }
        public string? SyncHash { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public List<VisitaLocal> Visitas { get; set; } = new();
    }
}
