namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>Datos de un cliente prospecto captado por el gestor.</summary>
    public class RegistrarProspectoRequest
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public Guid TipoDocumentoId { get; set; }
        public string? TipoDocumentoNombre { get; set; }
        public string NumeroDocumento { get; set; } = string.Empty;
        public Guid TipoPersonaId { get; set; }
        public string? TipoPersonaNombre { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public bool EsNacional { get; set; } = true;
        public string? FotoDocumentoBase64 { get; set; }
        public string? FotoLocalBase64 { get; set; }
    }

    /// <summary>
    /// Guarda un cliente prospecto. En MAUI persiste en SQLite (offline-first) y encola
    /// la sincronización; en web es un no-op.
    /// </summary>
    public interface IProspectoService
    {
        /// <summary>Guarda el prospecto localmente y encola el alta. Devuelve el Id local.</summary>
        Task<Guid> GuardarAsync(RegistrarProspectoRequest request);
    }
}
