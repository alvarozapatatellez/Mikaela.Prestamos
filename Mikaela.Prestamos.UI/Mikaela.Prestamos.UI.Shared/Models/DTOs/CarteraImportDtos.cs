using System.Collections.Generic;

namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class CarteraImportResultDto
    {
        public bool Success { get; set; }
        public int FilaInicio { get; set; }
        public int GestoresCreados { get; set; }
        public int ClientesCreados { get; set; }
        public int ClientesExistentes { get; set; }
        public int PrestamosCreados { get; set; }
        public int PagosImportados { get; set; }
        public int CuotasGeneradas { get; set; }
        public List<CarteraImportErrorDto> Errores { get; set; } = new();
    }

    public class CarteraImportErrorDto
    {
        public string? Fila { get; set; }
        public string? Hoja { get; set; }
        public string? CodigoPrestamo { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }
}
