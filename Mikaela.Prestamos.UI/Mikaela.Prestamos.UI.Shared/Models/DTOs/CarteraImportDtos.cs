using System;
using System.Collections.Generic;

namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class CarteraImportResultDto
    {
        public bool Success { get; set; }
        public bool PuedeImportar { get; set; }
        public int FilaInicio { get; set; }
        public int GestoresCreados { get; set; }
        public int ClientesCreados { get; set; }
        public int ClientesExistentes { get; set; }
        public int PrestamosCreados { get; set; }
        public int PagosImportados { get; set; }
        public int PagosReconstruidos { get; set; }
        public int CuotasGeneradas { get; set; }
        public List<CarteraImportFilaDto> Filas { get; set; } = new();
        public List<CarteraImportErrorDto> Errores { get; set; } = new();
        public List<string> Advertencias { get; set; } = new();
    }

    public class CarteraImportFilaDto
    {
        public int Fila { get; set; }
        public string CodigoPrestamo { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public bool ClienteExistente { get; set; }
        public string? CodigoGestor { get; set; }
        public string? GestorNombre { get; set; }
        public decimal Monto { get; set; }
        public decimal SaldoPendiente { get; set; }
        public int Cuotas { get; set; }
        public int Pagos { get; set; }
        public bool PagosReconstruidos { get; set; }
        public string Estado { get; set; } = "Error";
        public string? Mensaje { get; set; }
    }

    public class CarteraImportErrorDto
    {
        public string? Fila { get; set; }
        public string? Hoja { get; set; }
        public string? CodigoPrestamo { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }

    public class CarteraGestorDisponibleDto
    {
        public Guid Id { get; set; }
        public string AuthUserId { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public bool Activo { get; set; }
        public bool Vinculado { get; set; }
        public string? Mensaje { get; set; }
    }
}
