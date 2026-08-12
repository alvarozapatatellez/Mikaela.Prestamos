namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class IndicadoresPorGestorDto
    {
        public List<ColumnaGestorDto> Gestores { get; set; } = [];
        public List<IndicadorFilaDto> Filas { get; set; } = [];
        public DateOnly? FechaDesde { get; set; }
        public DateOnly? FechaHasta { get; set; }
    }

    public class ColumnaGestorDto
    {
        public string AuthUserId { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
    }

    public class IndicadorFilaDto
    {
        public string Key { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Formato { get; set; } = "decimal";
        public Dictionary<string, decimal> Valores { get; set; } = new();
        public decimal Total { get; set; }
    }
}
