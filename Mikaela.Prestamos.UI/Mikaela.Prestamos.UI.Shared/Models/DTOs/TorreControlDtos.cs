namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public class VisitaActivaDto
    {
        public Guid VisitaId { get; set; }
        public Guid RutaId { get; set; }
        public string NombreRuta { get; set; } = string.Empty;
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public Guid? ClienteId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string? PrestamoCodigo { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public DateTime FechaProgramada { get; set; }
        public DateTime? FechaInicio { get; set; }
        public double DuracionMinutos { get; set; }
        public bool? DentroGeocerca { get; set; }
        public double? DistanciaGeocercaMts { get; set; }
        public string EstadoAgendaNombre { get; set; } = string.Empty;
    }

    public class VisitaFinalizadaDto
    {
        public Guid VisitaId { get; set; }
        public Guid RutaId { get; set; }
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;
        public string? PrestamoCodigo { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public double DuracionMinutos { get; set; }
        public string Resultado { get; set; } = string.Empty;
        public bool? DentroGeocerca { get; set; }
        public bool RegistroPago { get; set; }
    }

    public class AlertaTorreDto
    {
        public string Tipo { get; set; } = string.Empty;
        public string Severidad { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
        public Guid VisitaId { get; set; }
        public Guid RutaId { get; set; }
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
    }

    public class RecorridoRutaDto
    {
        public Guid RutaId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public DateOnly Fecha { get; set; }
        public string EstadoRutaNombre { get; set; } = string.Empty;
        public List<RecorridoPuntoDto> Puntos { get; set; } = new();
    }

    public class RecorridoPuntoDto
    {
        public Guid VisitaId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string? PrestamoCodigo { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public double? LatitudFin { get; set; }
        public double? LongitudFin { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public double? DuracionMinutos { get; set; }
        public string EstadoAgendaNombre { get; set; } = string.Empty;
        public bool? DentroGeocerca { get; set; }
        public string? Resultado { get; set; }
    }

    public class RutasEstadisticasDto
    {
        public int RutasEnCurso { get; set; }
        public int VisitasEnCurso { get; set; }
        public int VisitasProgramadasHoy { get; set; }
        public int VisitasCompletadasHoy { get; set; }
        public double? DuracionPromedioMinutos { get; set; }
        public double PorcentajeDentroGeocerca { get; set; }
        public int FueraDeGeocerca { get; set; }
        public int CobrosRegistradosHoy { get; set; }
        public decimal MontoCobradoHoy { get; set; }
        public int AlertasProlongadasActivas { get; set; }
        public int TotalGestoresEnCampo { get; set; }
    }

    public class ClienteMapaDto
    {
        public Guid ClienteId { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public int? RadioGeocercaMts { get; set; }
        public string? GestorId { get; set; }
        public string GestorNombre { get; set; } = string.Empty;
        public bool TieneVisitaActiva { get; set; }
    }

    public class VisitaMapaDto
    {
        public Guid VisitaId { get; set; }
        public Guid RutaId { get; set; }
        public string NombreRuta { get; set; } = string.Empty;
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public Guid? ClienteId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string? PrestamoCodigo { get; set; }
        public string? Direccion { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public DateTime FechaProgramada { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public double? DuracionMinutos { get; set; }
        public string EstadoAgendaNombre { get; set; } = string.Empty;
        public bool? DentroGeocerca { get; set; }
        public string? Resultado { get; set; }
        public int? RadioGeocercaMts { get; set; }
    }

    public class RutaDiaDto
    {
        public Guid RutaId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public DateOnly Fecha { get; set; }
        public string EstadoRutaNombre { get; set; } = string.Empty;
        public int TotalVisitas { get; set; }
        public int VisitasConUbicacion { get; set; }
    }

    public class TorreControlConnectionInfo
    {
        public string AccessToken { get; set; } = string.Empty;
        public string HubUrl { get; set; } = string.Empty;
    }
}
