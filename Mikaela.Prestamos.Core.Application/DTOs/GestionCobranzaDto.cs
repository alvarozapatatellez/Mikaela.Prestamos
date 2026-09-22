namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class GestionCobranzaDto
    {
        public Guid Id { get; set; }
        public Guid PrestamoId { get; set; }
        public string PrestamoCodigo { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;
        public decimal MontoAprobado { get; set; }
        public DateTime FechaDesembolso { get; set; }
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public Guid? GestorCobranzaId { get; set; }
        public Guid EstadoId { get; set; }
        public string EstadoNombre { get; set; } = string.Empty;
        public DateTime? FechaAsignacion { get; set; }
        public string? Notas { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateGestionCobranzaRequest
    {
        public Guid PrestamoId { get; set; }
        public string GestorId { get; set; } = string.Empty;
        public Guid? GestorCobranzaId { get; set; }
        public Guid? EstadoId { get; set; }
        public string? Notas { get; set; }
    }

    public class AsignarGestorRequest
    {
        public string GestorId { get; set; } = string.Empty;
        public Guid? GestorCobranzaId { get; set; }
    }

    public class RegistroGestionDto
    {
        public Guid Id { get; set; }
        public Guid? GestionCobranzaId { get; set; }
        public Guid? GestionClienteId { get; set; }
        public Guid TipoGestionId { get; set; }
        public string TipoGestionNombre { get; set; } = string.Empty;
        public DateTime FechaGestion { get; set; }
        public DateTime? FechaInicio { get; set; }
        public double? DuracionMinutos { get; set; }
        public string? Resultado { get; set; }
        public string? Notas { get; set; }
        public string? PersonaContacto { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? FirmaObjectKey { get; set; }
        public string? FirmaUrl { get; set; }
        public string? EvidenciaFotografica { get; set; }
        public string? EvidenciaObjectKey { get; set; }
        public string? EvidenciaUrl { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateRegistroGestionRequest
    {
        /// <summary>Obligatorio cuando la actividad corresponde a una gestión de cobranza; opcional para actividades standalone (captación, cierre diario, etc.).</summary>
        public Guid? GestionCobranzaId { get; set; }
        public Guid? GestionClienteId { get; set; }
        public Guid? AgendaGestionId { get; set; }
        public Guid TipoGestionId { get; set; }

        /// <summary>Respaldo para resolver el TipoGestion por nombre si TipoGestionId viene vacío (útil para push offline).</summary>
        public string? TipoGestionNombre { get; set; }

        public DateTime FechaGestion { get; set; }
        public DateTime? FechaInicio { get; set; }
        public string? Resultado { get; set; }
        public string? Notas { get; set; }
        public string? PersonaContacto { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? EvidenciaFotografica { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
    }
}
