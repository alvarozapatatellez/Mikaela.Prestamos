namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class ContratoTemplateDto
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string TipoContrato { get; set; } = string.Empty;
        public string TipoPlantilla { get; set; } = "Contrato";
        public string ModuloAplicacion { get; set; } = "Prestamos";
        public string ContenidoPlantilla { get; set; } = string.Empty;
        public bool EstaActiva { get; set; }
        public int Orden { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateContratoTemplateRequest
    {
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string TipoContrato { get; set; } = string.Empty;
        public string TipoPlantilla { get; set; } = "Contrato";
        public string ModuloAplicacion { get; set; } = "Prestamos";
        public string ContenidoPlantilla { get; set; } = string.Empty;
        public bool EstaActiva { get; set; } = true;
        public int Orden { get; set; } = 0;
    }

    public class UpdateContratoTemplateRequest
    {
        public string? Nombre { get; set; }
        public string? Descripcion { get; set; }
        public string? TipoContrato { get; set; }
        public string? TipoPlantilla { get; set; }
        public string? ModuloAplicacion { get; set; }
        public string? ContenidoPlantilla { get; set; }
        public bool? EstaActiva { get; set; }
        public int? Orden { get; set; }
    }
}
