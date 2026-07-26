namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class ClienteDto
    {
        public Guid Id { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public Guid TipoDocumentoId { get; set; }
        public string TipoDocumentoNombre { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public Guid TipoPersonaId { get; set; }
        public string TipoPersonaNombre { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public Guid? ClasificacionId { get; set; }
        public string? ClasificacionNombre { get; set; }
        public bool EsNacional { get; set; }
        public string? GestorId { get; set; }
        public string? GestorNombre { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateClienteRequest
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public Guid TipoDocumentoId { get; set; }
        public string NumeroDocumento { get; set; } = string.Empty;
        public Guid TipoPersonaId { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public Guid? ClasificacionId { get; set; }
        public bool EsNacional { get; set; } = true;
        public string? GestorId { get; set; }
    }

    public class UpdateClienteRequest
    {
        public string? NombreCompleto { get; set; }
        public Guid? TipoDocumentoId { get; set; }
        public string? NumeroDocumento { get; set; }
        public Guid? TipoPersonaId { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public Guid? ClasificacionId { get; set; }
        public bool? EsNacional { get; set; }
        public string? GestorId { get; set; }
    }
}

public class AssignGestorRequest
{
    public string GestorId { get; set; } = string.Empty;
}
