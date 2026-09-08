namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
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
        public string? AuthUserId { get; set; }
    }

    public class CreateGestorWithUserRequest
    {
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public List<Guid>? RoleIds { get; set; }
    }
}