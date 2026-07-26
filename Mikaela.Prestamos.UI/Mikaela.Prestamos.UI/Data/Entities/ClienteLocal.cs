using System.ComponentModel.DataAnnotations;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    public class ClienteLocal
    {
        [Key]
        public Guid Id { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public double? RadioGeocercaMetros { get; set; }
        public string? GestorId { get; set; }
        public string? GestorNombre { get; set; }
        public bool IsActive { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
