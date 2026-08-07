namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public enum TipoAccionGestion
    {
        Ninguna = 0,
        Desembolso = 1,
        SolicitudCredito = 2
    }

    public class TipoGestionDto
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool IsActive { get; set; }
        public bool ActivaParaVisita { get; set; }
        public TipoAccionGestion TipoAccion { get; set; }
        public DateTime? ActivaDesde { get; set; }
        public DateTime? ActivaHasta { get; set; }
    }

    public class CreateTipoGestionRequest
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool ActivaParaVisita { get; set; } = true;
        public TipoAccionGestion TipoAccion { get; set; }
        public DateTime? ActivaDesde { get; set; }
        public DateTime? ActivaHasta { get; set; }
    }

    public class UpdateTipoGestionRequest
    {
        public string? Nombre { get; set; }
        public string? Descripcion { get; set; }
        public bool? ActivaParaVisita { get; set; }
        public bool? IsActive { get; set; }
        public TipoAccionGestion? TipoAccion { get; set; }
        public DateTime? ActivaDesde { get; set; }
        public DateTime? ActivaHasta { get; set; }
    }
}
