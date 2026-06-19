namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class ReglaNegocioClasificacionDto
    {
        public Guid Id { get; set; }
        public Guid ClasificacionId { get; set; }
        public string ClasificacionNombre { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;
        public string Valor { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
    }

    public class CreateReglaNegocioClasificacionRequest
    {
        public Guid ClasificacionId { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;
        public string Valor { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
    }

    public class UpdateReglaNegocioClasificacionRequest
    {
        public string? Valor { get; set; }
        public string? Descripcion { get; set; }
    }
}
