namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class CatalogoItemDto
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Codigo { get; set; }
        public string? Descripcion { get; set; }
        public string? Simbolo { get; set; }
        public bool IsActive { get; set; }
        public bool ActivaParaVisita { get; set; } = true;
        public TipoAccionGestion TipoAccion { get; set; }
    }
}