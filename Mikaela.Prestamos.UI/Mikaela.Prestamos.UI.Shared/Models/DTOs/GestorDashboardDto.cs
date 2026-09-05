namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class GestorDashboardDto
    {
        public bool EsGestor { get; set; }
        public string? NombreGestor { get; set; }
        public bool TieneRutaActiva { get; set; }
        public Guid? RutaActivaId { get; set; }
        public string? RutaActivaNombre { get; set; }
        public int TotalVisitasHoy { get; set; }
        public int VisitasPendientes { get; set; }
        public int VisitasEnCurso { get; set; }
        public int VisitasRealizadas { get; set; }
        public int VisitasCanceladas { get; set; }
        public decimal RecaudadoHoy { get; set; }
        public int ClientesNuevos { get; set; }
        public int PendientesSync { get; set; }
        public bool IsOnline { get; set; }
    }
}
