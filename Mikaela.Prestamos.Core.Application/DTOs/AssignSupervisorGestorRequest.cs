namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class AssignSupervisorGestorRequest
    {
        public string SupervisorAuthUserId { get; set; } = string.Empty;
        public string SubordinateAuthUserId { get; set; } = string.Empty;
    }
}
