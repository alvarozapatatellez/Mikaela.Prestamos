using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using NetTopologySuite.Geometries;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class AgendaGestion : TenantEntity
    {
        public Guid? GestionCobranzaId { get; set; }
        public GestionCobranza? GestionCobranza { get; set; }

        public Guid? GestionClienteId { get; set; }
        public GestionCliente? GestionCliente { get; set; }

        public Guid? RutaVisitaId { get; set; }
        public RutaVisita? RutaVisita { get; set; }

        public string GestorId { get; set; } = string.Empty;
        public DateTime FechaProgramada { get; set; }
        public DateTime? FechaRealizada { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }

        public string? DireccionVisita { get; set; }
        public bool Confirmada { get; set; }

        public Guid TipoVisitaId { get; set; }
        public TipoVisita TipoVisita { get; set; } = null!;

        public Guid EstadoAgendaId { get; set; }
        public EstadoAgenda EstadoAgenda { get; set; } = null!;

        public Point? UbicacionInicio { get; set; }
        public Point? UbicacionFin { get; set; }
        public string? Notas { get; set; }

        public string? Resultado { get; set; }
        public string? PersonaContacto { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? FirmaObjectKey { get; set; }
        public string? FirmaUrl { get; set; }
        public string? EvidenciaFotografica { get; set; }
        public string? EvidenciaObjectKey { get; set; }
        public string? EvidenciaUrl { get; set; }

        public bool? DentroGeocerca { get; set; }
        public double? DistanciaGeocercaMts { get; set; }

        public Guid? RegistroGestionId { get; set; }
        public RegistroGestion? RegistroGestion { get; set; }

        public Guid? PagoId { get; set; }
        public Pago? Pago { get; set; }

        /// <summary>
        /// Registros de gestión (actividades) realizados durante esta visita.
        /// </summary>
        public ICollection<RegistroGestion> Registros { get; set; } = new List<RegistroGestion>();
    }
}
