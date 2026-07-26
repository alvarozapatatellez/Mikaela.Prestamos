namespace Mikaela.Prestamos.Core.Application.DTOs
{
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
