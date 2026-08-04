namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class NotificacionDto
    {
        public Guid Id { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
        public bool Leida { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class NotificacionesResumenDto
    {
        public int TotalNoLeidas { get; set; }
        public List<NotificacionDto> Notificaciones { get; set; } = [];
        public List<CuotaProximaMoraDto> CuotasProximasMora { get; set; } = [];
    }
}
