using System.ComponentModel.DataAnnotations;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    public class ConfigLocal
    {
        [Key]
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
