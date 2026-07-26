using System.ComponentModel.DataAnnotations;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    public class PermisoLocal
    {
        [Key]
        public string Id { get; set; } = string.Empty;
        public string Recurso { get; set; } = string.Empty;
        public string Accion { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
    }
}
