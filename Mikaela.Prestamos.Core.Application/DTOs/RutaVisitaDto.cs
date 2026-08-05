using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class RutaVisitaDto
    {
        public Guid Id { get; set; }
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public string? Nombre { get; set; }
        public DateOnly Fecha { get; set; }
        public Guid EstadoRutaId { get; set; }
        public string EstadoRutaNombre { get; set; } = string.Empty;
        public bool EsRutaCobroAutomatica { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<AgendaGestionDto> Visitas { get; set; } = [];
    }

    public class CreateRutaVisitaRequest
    {
        public string GestorId { get; set; } = string.Empty;
        public string? Nombre { get; set; }
        public DateOnly Fecha { get; set; }
        public List<CrearVisitaEnRuta> Visitas { get; set; } = [];
    }

    public class CrearVisitaEnRuta
    {
        public Guid GestionCobranzaId { get; set; }
        public DateTime FechaProgramada { get; set; }
        public Guid TipoVisitaId { get; set; }
        public string? DireccionVisita { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public string? Notas { get; set; }
    }

    public class AgendaGestionDto
    {
        public Guid Id { get; set; }
        public Guid GestionCobranzaId { get; set; }
        public Guid? RutaVisitaId { get; set; }
        public string GestorId { get; set; } = string.Empty;
        public DateTime FechaProgramada { get; set; }
        public DateTime? FechaRealizada { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public string? DireccionVisita { get; set; }
        public bool Confirmada { get; set; }
        public Guid TipoVisitaId { get; set; }
        public string TipoVisitaNombre { get; set; } = string.Empty;
        public Guid EstadoAgendaId { get; set; }
        public string EstadoAgendaNombre { get; set; } = string.Empty;
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public double? LatitudFin { get; set; }
        public double? LongitudFin { get; set; }
        public string? Notas { get; set; }
        public string? Resultado { get; set; }
        public string? PersonaContacto { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? EvidenciaFotografica { get; set; }
        public bool? DentroGeocerca { get; set; }
        public double? DistanciaGeocercaMts { get; set; }
        public double? DuracionMinutos { get; set; }
        public Guid? RegistroGestionId { get; set; }
        public Guid? PagoId { get; set; }
        public Guid? PrestamoId { get; set; }
        public string? ClienteNombre { get; set; }
        public string? DireccionCliente { get; set; }
        public string? TelefonoCliente { get; set; }
    }

    public class IniciarVisitaRequest
    {
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
    }

    public class CompletarVisitaRequest
    {
        public double? LatitudFin { get; set; }
        public double? LongitudFin { get; set; }
        public string? Notas { get; set; }
        public string? Resultado { get; set; }
        public string? PersonaContacto { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? EvidenciaFotografica { get; set; }
        public List<Guid> ActividadIds { get; set; } = [];
    }

    public class GenerarRutasCobroRequest
    {
        public DateOnly Fecha { get; set; }
    }

    public class RutaCobroSugeridaDto
    {
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public DateOnly Fecha { get; set; }
        public List<VisitaCobroSugeridaDto> Visitas { get; set; } = [];
    }

    public class VisitaCobroSugeridaDto
    {
        public Guid GestionCobranzaId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string PrestamoCodigo { get; set; } = string.Empty;
        public int NumeroCuota { get; set; }
        public DateTime FechaProgramada { get; set; }
        public string TipoVisitaNombre { get; set; } = string.Empty;
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public decimal MontoCuota { get; set; }
    }
}
