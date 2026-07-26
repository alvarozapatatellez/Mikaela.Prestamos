namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class SupervisorAsignacionDto
    {
        public Guid Id { get; set; }
        public string SupervisorAuthUserId { get; set; } = string.Empty;
        public string SubordinateAuthUserId { get; set; } = string.Empty;
        public string SubordinateNombre { get; set; } = string.Empty;
        public DateTime FechaAsignacion { get; set; }
    }
}
