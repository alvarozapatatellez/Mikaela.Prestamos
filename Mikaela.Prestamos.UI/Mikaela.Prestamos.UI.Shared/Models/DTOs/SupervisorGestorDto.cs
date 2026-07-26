namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class SupervisorAsignacionDto
    {
        public Guid Id { get; set; }
        public string SupervisorAuthUserId { get; set; } = string.Empty;
        public string SubordinateAuthUserId { get; set; } = string.Empty;
        public string SubordinateNombre { get; set; } = string.Empty;
        public DateTime FechaAsignacion { get; set; }
    }

    public class AssignSupervisorGestorRequest
    {
        public string SupervisorAuthUserId { get; set; } = string.Empty;
        public string SubordinateAuthUserId { get; set; } = string.Empty;
    }

    public class SupervisorInfoDto
    {
        public string AuthUserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
    }
}
