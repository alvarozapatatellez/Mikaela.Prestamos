namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class ParametroGeneralDto
    {
        public Guid Id { get; set; }
        public string Clave { get; set; } = string.Empty;
        public string Valor { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Modulo { get; set; }
        public bool EsSistema { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateParametroRequest
    {
        public string Clave { get; set; } = string.Empty;
        public string Valor { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Modulo { get; set; }
        public bool EsSistema { get; set; }
    }

    public class UpdateParametroRequest
    {
        public string Valor { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Modulo { get; set; }
    }
}