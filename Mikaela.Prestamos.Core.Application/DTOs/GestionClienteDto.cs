namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class GestionClienteDto
    {
        public Guid Id { get; set; }
        public Guid ClienteId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string ClienteDocumento { get; set; } = string.Empty;
        public Guid? PrestamoId { get; set; }
        public string? PrestamoCodigo { get; set; }
        public Guid TipoGestionId { get; set; }
        public string TipoGestionNombre { get; set; } = string.Empty;
        public Guid EstadoId { get; set; }
        public string EstadoNombre { get; set; } = string.Empty;
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public DateTime FechaProgramada { get; set; }
        public DateTime? FechaAsignacion { get; set; }
        public DateTime? FechaEjecucion { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public string? Notas { get; set; }
        public int Prioridad { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateGestionClienteRequest
    {
        public Guid ClienteId { get; set; }
        public Guid? PrestamoId { get; set; }
        public Guid TipoGestionId { get; set; }
        public Guid? EstadoId { get; set; }
        public string GestorId { get; set; } = string.Empty;
        public DateTime FechaProgramada { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public string? Notas { get; set; }
        public int Prioridad { get; set; }
    }

    public class UpdateGestionClienteRequest
    {
        public Guid? TipoGestionId { get; set; }
        public Guid? EstadoId { get; set; }
        public string? GestorId { get; set; }
        public DateTime? FechaProgramada { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public string? Notas { get; set; }
        public int? Prioridad { get; set; }
    }
}
