namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class TipoPrestamoDto
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public decimal TasaDefecto { get; set; }
        public int PlazoMaximoMeses { get; set; }
    }
}
