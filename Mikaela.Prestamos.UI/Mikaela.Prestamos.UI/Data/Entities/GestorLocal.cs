using System.ComponentModel.DataAnnotations;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    public class GestorLocal
    {
        [Key]
        public Guid Id { get; set; }
        public string AuthUserId { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public bool IsActive { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
