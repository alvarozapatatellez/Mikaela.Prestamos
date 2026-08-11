using System.ComponentModel.DataAnnotations;
using Mikaela.Prestamos.UI.Services;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    /// <summary>
    /// Cierre diario del gestor persistido en el dispositivo (offline-first). Se sincroniza
    /// (push) como CierreDiario al servidor cuando hay conexión. Uno por gestor y fecha.
    /// </summary>
    public class CierreDiarioLocal : ILocalEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>AuthUserId del gestor que realizó el cierre.</summary>
        public string GestorId { get; set; } = string.Empty;

        /// <summary>Fecha del cierre (solo el día).</summary>
        public DateTime FechaCierre { get; set; }

        /// <summary>Id del cierre en el servidor una vez sincronizado.</summary>
        public Guid? ServerCierreId { get; set; }

        public decimal MontoRecaudado { get; set; }
        public decimal MontoPrestado { get; set; }
        public decimal Diferencia { get; set; }

        public int CantidadCobros { get; set; }
        public int CantidadGestiones { get; set; }
        public int CantidadSolicitudes { get; set; }
        public int CantidadCaptaciones { get; set; }
        public int CantidadDesembolsos { get; set; }

        public string? Observaciones { get; set; }
        public string Estado { get; set; } = "Abierto";

        public bool IsSynced { get; set; }
        public string? SyncHash { get; set; }
        public string? ErrorSync { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
