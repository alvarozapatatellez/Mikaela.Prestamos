using System;
using System.Collections.Generic;

namespace Mikaela.Prestamos.Core.Application.DTOs
{
    /// <summary>
    /// Resultado del procesamiento de una carga incremental de cartera desde un archivo Excel.
    /// La validación y la importación comparten el mismo contrato: la vista previa muestra
    /// exactamente lo que se va a escribir.
    /// </summary>
    public class CarteraImportResultDto
    {
        public bool Success { get; set; }

        /// <summary>True solo si todas las filas son válidas y hay al menos un préstamo.</summary>
        public bool PuedeImportar { get; set; }

        public int FilaInicio { get; set; }
        public int GestoresCreados { get; set; }
        public int ClientesCreados { get; set; }
        public int ClientesExistentes { get; set; }
        public int PrestamosCreados { get; set; }
        public int PagosImportados { get; set; }
        public int PagosReconstruidos { get; set; }
        public int CuotasGeneradas { get; set; }

        /// <summary>Detalle por fila para la previsualización antes de importar.</summary>
        public List<CarteraImportFilaDto> Filas { get; set; } = new();

        public List<CarteraImportErrorDto> Errores { get; set; } = new();

        /// <summary>Observaciones que no bloquean la carga (datos que se normalizan o se ignoran).</summary>
        public List<string> Advertencias { get; set; } = new();
    }

    public class CarteraImportErrorDto
    {
        public string? Fila { get; set; }
        public string? Hoja { get; set; }
        public string? CodigoPrestamo { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }

    /// <summary>
    /// Previsualización de una fila de la hoja "Préstamos": qué cliente y gestor se
    /// resolverán, cuántas cuotas y pagos se generarán y si la fila es importable.
    /// </summary>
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

    /// <summary>
    /// Gestor disponible para la carga: ya existe en el sistema y está vinculado a un
    /// usuario real de Auth. El código es el userName del usuario.
    /// </summary>
    public class CarteraGestorDisponibleDto
    {
        public Guid Id { get; set; }
        public string AuthUserId { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public bool Activo { get; set; }

        /// <summary>False cuando el gestor local no tiene un usuario de Auth válido.</summary>
        public bool Vinculado { get; set; }

        public string? Mensaje { get; set; }
    }

    /// <summary>Fila de la hoja "Préstamos" ya parseada y validada.</summary>
    public class CarteraPrestamoRow
    {
        public int Fila { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public string TipoDocumento { get; set; } = "Cédula";
        public string TipoPersona { get; set; } = "Natural";
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public string? Direccion { get; set; }

        public string CodigoPrestamo { get; set; } = string.Empty;
        public DateTime FechaDesembolso { get; set; }
        public bool FechaDesembolsoInformada { get; set; }
        public decimal MontoPrestado { get; set; }
        public decimal TasaInteres { get; set; }
        public int NumeroPagos { get; set; }
        public decimal ValorCuota { get; set; }
        public string Frecuencia { get; set; } = "Diario";
        public string Moneda { get; set; } = "NIO";
        public string TipoPrestamo { get; set; } = "Personal";
        public decimal SaldoPendiente { get; set; }
        public bool SaldoPendienteInformado { get; set; }
        public string Estado { get; set; } = "Activo";

        /// <summary>Código de usuario de Auth del gestor (userName, email o nombre completo).</summary>
        public string? CodigoGestor { get; set; }
    }

    /// <summary>Fila de la hoja "Pagos Históricos" ya parseada.</summary>
    public class CarteraPagoRow
    {
        public int Fila { get; set; }
        public string CodigoPrestamo { get; set; } = string.Empty;
        public DateTime FechaPago { get; set; }
        public decimal MontoPagado { get; set; }
        public string MetodoPago { get; set; } = "Efectivo";
    }

    /// <summary>Fila de la hoja "Gestores" ya parseada (solo referencia, no crea gestores).</summary>
    public class CarteraGestorRow
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }
    }
}
