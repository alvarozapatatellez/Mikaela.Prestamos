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
    }
}
