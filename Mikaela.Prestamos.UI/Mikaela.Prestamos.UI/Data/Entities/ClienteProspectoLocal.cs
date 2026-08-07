using System.ComponentModel.DataAnnotations;
using Mikaela.Prestamos.UI.Services;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    public class ClienteProspectoLocal : ILocalEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>Id del Cliente en el servidor una vez sincronizado.</summary>
        public Guid? ServerClienteId { get; set; }

        public string NombreCompleto { get; set; } = string.Empty;
        public Guid? TipoDocumentoId { get; set; }
        public string? TipoDocumentoNombre { get; set; }
        public string NumeroDocumento { get; set; } = string.Empty;
        public Guid? TipoPersonaId { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public bool EsNacional { get; set; } = true;

        public string? FotoDocumentoBase64 { get; set; }
        public string? FotoLocalBase64 { get; set; }

        /// <summary>Pendiente, Sincronizado, Error.</summary>
        public string Estado { get; set; } = "Pendiente";

        public bool IsSynced { get; set; }
        public string? SyncHash { get; set; }
        public string? ErrorSync { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
