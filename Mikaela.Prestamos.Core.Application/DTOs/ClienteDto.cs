namespace Mikaela.Prestamos.Core.Application.DTOs
{
    /// <summary>Filtros y paginación para el listado de clientes.</summary>
    public class ClienteFiltrosDto
    {
        /// <summary>Coincide con nombre, documento, teléfono o correo del cliente.</summary>
        public string? Buscar { get; set; }
        public Guid? GestorId { get; set; }
        /// <summary>null = todos, true = activos, false = inactivos ("eliminados").</summary>
        public bool? Activos { get; set; }
        public int Pagina { get; set; } = 1;
        public int TamanoPagina { get; set; } = 20;
    }

    public class ClienteListPagedDto
    {
        public List<ClienteDto> Items { get; set; } = [];
        public int Pagina { get; set; }
        public int TamanoPagina { get; set; }
        public int TotalRegistros { get; set; }
        public int TotalPaginas { get; set; }
    }

    /// <summary>Cliente inactivo para la sección de recuperación de cartera.</summary>
    public class ClienteRecuperacionDto
    {
        public Guid Id { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public string? GestorId { get; set; }
        public string? GestorNombre { get; set; }
        /// <summary>Número de préstamos con saldo pendiente mayor a cero.</summary>
        public int PrestamosConSaldo { get; set; }
        /// <summary>Suma del saldo pendiente de los préstamos vigentes del cliente.</summary>
        public decimal TotalSaldoPendiente { get; set; }
    }

    public class ClienteRecuperacionPagedDto
    {
        public List<ClienteRecuperacionDto> Items { get; set; } = [];
        public int Pagina { get; set; }
        public int TamanoPagina { get; set; }
        public int TotalRegistros { get; set; }
        public int TotalPaginas { get; set; }
    }

    public class ClienteDto
    {
        public Guid Id { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public Guid TipoDocumentoId { get; set; }
        public string TipoDocumentoNombre { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public Guid TipoPersonaId { get; set; }
        public string TipoPersonaNombre { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public Guid? ClasificacionId { get; set; }
        public string? ClasificacionNombre { get; set; }
        public bool EsNacional { get; set; }
        public string? GestorId { get; set; }
        public string? GestorNombre { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateClienteRequest
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public Guid TipoDocumentoId { get; set; }
        public string NumeroDocumento { get; set; } = string.Empty;
        public Guid TipoPersonaId { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public Guid? ClasificacionId { get; set; }
        public bool EsNacional { get; set; } = true;
        public string? GestorId { get; set; }
    }

    public class UpdateClienteRequest
    {
        public string? NombreCompleto { get; set; }
        public Guid? TipoDocumentoId { get; set; }
        public string? NumeroDocumento { get; set; }
        public Guid? TipoPersonaId { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public Guid? ClasificacionId { get; set; }
        public bool? EsNacional { get; set; }
        public string? GestorId { get; set; }
    }
}

public class AssignGestorRequest
{
    public string GestorId { get; set; } = string.Empty;
}
