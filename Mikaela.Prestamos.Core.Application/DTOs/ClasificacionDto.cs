namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class ClasificacionDto
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateClasificacionRequest
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
    }

    public class UpdateClasificacionRequest
    {
        public string? Nombre { get; set; }
        public string? Descripcion { get; set; }
    }
}
