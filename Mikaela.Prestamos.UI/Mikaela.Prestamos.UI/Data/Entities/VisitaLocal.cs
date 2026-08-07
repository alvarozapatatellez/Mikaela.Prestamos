using System.ComponentModel.DataAnnotations;
using Mikaela.Prestamos.UI.Services;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    public class VisitaLocal : ILocalEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>Id de la AgendaGestion en el servidor (null hasta sincronizar).</summary>
        public Guid? ServerVisitaId { get; set; }

        public Guid RutaLocalId { get; set; }
        public RutaLocal? Ruta { get; set; }

        public Guid? GestionCobranzaId { get; set; }
        public Guid? GestionClienteId { get; set; }
        public Guid? PrestamoId { get; set; }
        public string? ClienteNombre { get; set; }
        public string? DireccionCliente { get; set; }
        public string? TelefonoCliente { get; set; }

        public int Orden { get; set; }
        public DateTime FechaProgramada { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public DateTime? FechaRealizada { get; set; }

        /// <summary>Pendiente, EnCurso, Realizada, Cancelada.</summary>
        public string EstadoAgendaNombre { get; set; } = "Pendiente";

        public string TipoVisitaNombre { get; set; } = "Cobro";
        public Guid? TipoVisitaId { get; set; }

        public double? LatitudInicio { get; set; }
        public double? LongitudInicio { get; set; }
        public double? LatitudFin { get; set; }
        public double? LongitudFin { get; set; }

        public bool? DentroGeocerca { get; set; }
        public double? DistanciaGeocercaMts { get; set; }
        public double? DuracionMinutos { get; set; }

        public string? Notas { get; set; }
        public string? Resultado { get; set; }
        public string? PersonaContacto { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? EvidenciaFotografica { get; set; }

        /// <summary>Ids de actividades adicionales separados por coma (JSON array o CSV).</summary>
        public string? ActividadIdsJson { get; set; }

        public PagoLocal? Pago { get; set; }

        public bool IsSynced { get; set; }
        public string? SyncHash { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
