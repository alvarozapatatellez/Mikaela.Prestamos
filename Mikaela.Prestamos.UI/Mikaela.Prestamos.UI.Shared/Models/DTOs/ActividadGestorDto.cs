namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    /// <summary>Solicitud para registrar una actividad del gestor en la trazabilidad.</summary>
    public class RegistrarActividadGestorRequest
    {
        /// <summary>Nombre del TipoGestion (se resuelve al sincronizar si no se conoce el Id localmente).</summary>
        public string? TipoGestionNombre { get; set; }
        public Guid? GestionCobranzaId { get; set; }
        public Guid? GestionClienteId { get; set; }
        public Guid? AgendaGestionId { get; set; }
        public Guid? PrestamoId { get; set; }
        public Guid? ClienteProspectoId { get; set; }
        public Guid? PagoLocalId { get; set; }
        public DateTime FechaGestion { get; set; } = DateTime.Now;
        public DateTime? FechaInicio { get; set; }
        public string? Resultado { get; set; }
        public string? Notas { get; set; }
        public string? PersonaContacto { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? EvidenciaFotografica { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public decimal? Monto { get; set; }
    }

/// <summary>Actividad del gestor para mostrar en el dispositivo (local + estado de sync).</summary>
    public class ActividadGestorDto
    {
        public Guid Id { get; set; }
        public string GestorId { get; set; } = string.Empty;
        public string TipoGestionNombre { get; set; } = string.Empty;
        public Guid? GestionCobranzaId { get; set; }
        public Guid? GestionClienteId { get; set; }
        public Guid? AgendaGestionId { get; set; }
        public Guid? PrestamoId { get; set; }
        public Guid? ClienteProspectoId { get; set; }
        public Guid? PagoLocalId { get; set; }
        public DateTime FechaGestion { get; set; }
        public DateTime? FechaInicio { get; set; }
        public string? Resultado { get; set; }
        public string? Notas { get; set; }
        public string? PersonaContacto { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public decimal? Monto { get; set; }
        public bool IsSynced { get; set; }
        public string? ErrorSync { get; set; }
    }

    /// <summary>
    /// Resumen contable de la jornada del gestor calculado sobre los datos del dispositivo,
    /// con las mismas fuentes que se guardan en el cierre diario (pagos, actividades, prospectos).
    /// </summary>
    public class ResumenJornadaDto
    {
        public int Cobros { get; set; }
        public int Gestiones { get; set; }
        public int Captaciones { get; set; }
        public int Desembolsos { get; set; }
    }
}
