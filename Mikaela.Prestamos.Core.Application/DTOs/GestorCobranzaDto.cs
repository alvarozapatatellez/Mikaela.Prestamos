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

        // Auth user info (enriched by API layer)
        public string? AuthUserName { get; set; }
        public string? AuthUserEmail { get; set; }
        public bool? AuthUserIsActive { get; set; }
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

        // Permite vincular un usuario de Auth existente a un gestor que quedó
        // sin usuario (ej. creado por importación de cartera).
        public string? AuthUserId { get; set; }
    }
}
