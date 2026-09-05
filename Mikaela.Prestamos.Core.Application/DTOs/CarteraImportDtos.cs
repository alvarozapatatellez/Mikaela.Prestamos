using System;

namespace Mikaela.Prestamos.Core.Application.DTOs
{
    /// <summary>
    /// Resultado del procesamiento de una carga inicial de cartera desde un archivo Excel.
    /// </summary>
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
        public System.Collections.Generic.List<CarteraImportErrorDto> Errores { get; set; } = new();
    }

    public class CarteraImportErrorDto
    {
        public string? Fila { get; set; }
        public string? Hoja { get; set; }
        public string? CodigoPrestamo { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }

    /// <summary>Fila de la hoja "Préstamos" ya parseada y validada.</summary>
    public class CarteraPrestamoRow
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public string TipoDocumento { get; set; } = "Cédula";
        public string TipoPersona { get; set; } = "Natural";
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? Direccion { get; set; }

        public string CodigoPrestamo { get; set; } = string.Empty;
        public DateTime FechaDesembolso { get; set; }
        public decimal MontoPrestado { get; set; }
        public decimal TasaInteres { get; set; }
        public int NumeroPagos { get; set; }
        public decimal ValorCuota { get; set; }
        public string Frecuencia { get; set; } = "Diario";
        public string Moneda { get; set; } = "NIO";
        public string TipoPrestamo { get; set; } = "Personal";
        public decimal SaldoPendiente { get; set; }
        public string Estado { get; set; } = "Activo";
        public string? NombreGestor { get; set; }
    }

    /// <summary>Fila de la hoja "Pagos Históricos" ya parseada.</summary>
    public class CarteraPagoRow
    {
        public string CodigoPrestamo { get; set; } = string.Empty;
        public DateTime FechaPago { get; set; }
        public decimal MontoPagado { get; set; }
        public string MetodoPago { get; set; } = "Efectivo";
    }

    /// <summary>Fila de la hoja "Gestores" ya parseada.</summary>
    public class CarteraGestorRow
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }
    }
}
