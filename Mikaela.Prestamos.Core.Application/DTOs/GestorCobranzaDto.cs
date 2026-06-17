namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class GestorCobranzaDto
    {
        public Guid Id { get; set; }
        public string AuthUserId { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateGestorCobranzaRequest
    {
        public string AuthUserId { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }
    }

    public class UpdateGestorCobranzaRequest
    {
        public string? NombreCompleto { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
    }
}
