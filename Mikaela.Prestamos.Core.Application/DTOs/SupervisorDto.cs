namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class SupervisorDto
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

    public class CreateSupervisorRequest
    {
        public string AuthUserId { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }
    }

    public class UpdateSupervisorRequest
    {
        public string? NombreCompleto { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
    }

    public class CreateSupervisorWithUserRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public List<Guid>? RoleIds { get; set; }
    }
}
