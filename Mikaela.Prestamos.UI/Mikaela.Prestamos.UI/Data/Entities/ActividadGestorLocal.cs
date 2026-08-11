using System.ComponentModel.DataAnnotations;
using Mikaela.Prestamos.UI.Services;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    /// <summary>
    /// Trazabilidad offline de las actividades del gestor. Cada acción del gestor
    /// (visita, pago, captación, solicitud, cierre diario) se guarda aquí y se
    /// sincroniza como RegistroGestion contra el servidor.
    /// </summary>
    public class ActividadGestorLocal : ILocalEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>AuthUserId del gestor que realizó la actividad.</summary>
        public string GestorId { get; set; } = string.Empty;

        /// <summary>Guid.Empty si aún no se resuelve el TipoGestion (se resuelve por nombre al sincronizar).</summary>
        public Guid TipoGestionId { get; set; }
        public string TipoGestionNombre { get; set; } = string.Empty;

        public Guid? GestionCobranzaId { get; set; }
        public Guid? GestionClienteId { get; set; }
        public Guid? AgendaGestionId { get; set; }
        public Guid? PrestamoId { get; set; }

        /// <summary>Id local del cliente prospecto capturado (si aplica).</summary>
        public Guid? ClienteProspectoId { get; set; }

        /// <summary>Id local del pago registrado (si aplica).</summary>
        public Guid? PagoLocalId { get; set; }

        public DateTime FechaGestion { get; set; }
        public DateTime? FechaInicio { get; set; }
        public string? Resultado { get; set; }
        public string? Notas { get; set; }
        public string? PersonaContacto { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? EvidenciaFotografica { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public decimal? Monto { get; set; }

        public bool IsSynced { get; set; }
        public string? SyncHash { get; set; }
        public string? ErrorSync { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
