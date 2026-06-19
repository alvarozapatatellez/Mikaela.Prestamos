namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class ConsecutivoDto
    {
        public Guid Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string? Entidad { get; set; }
        public string? EntidadNombre { get; set; }
        public string? Prefijo { get; set; }
        public string? Sufijo { get; set; }
        public int Longitud { get; set; }
        public int ValorActual { get; set; }
        public string SiguienteValor { get; set; } = string.Empty;
    }

    public class CreateConsecutivoRequest
    {
        public string Codigo { get; set; } = string.Empty;
        public string? Entidad { get; set; }
        public string? Prefijo { get; set; }
        public string? Sufijo { get; set; }
        public int Longitud { get; set; }
        public int ValorActual { get; set; }
    }

    public class UpdateConsecutivoRequest
    {
        public string? Entidad { get; set; }
        public string? Prefijo { get; set; }
        public string? Sufijo { get; set; }
        public int? Longitud { get; set; }
        public int? ValorActual { get; set; }
    }
}
