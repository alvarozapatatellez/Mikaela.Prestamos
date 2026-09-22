using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using NetTopologySuite.Geometries;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class RegistroGestion : TenantEntity
    {
        public Guid? GestionCobranzaId { get; set; }
        public GestionCobranza? GestionCobranza { get; set; }

        public Guid? GestionClienteId { get; set; }
        public GestionCliente? GestionCliente { get; set; }

        public Guid TipoGestionId { get; set; }
        public TipoGestion TipoGestion { get; set; } = null!;

        public DateTime FechaGestion { get; set; }

        /// <summary>
        /// Momento en que el gestor inició la actividad; permite calcular la duración de cada gestión.
        /// </summary>
        public DateTime? FechaInicio { get; set; }
        public string? Resultado { get; set; }
        public string? Notas { get; set; }
        public string? PersonaContacto { get; set; }
        public string? FirmaBase64 { get; set; }
        public string? FirmaObjectKey { get; set; }
        public string? FirmaUrl { get; set; }
        public string? EvidenciaFotografica { get; set; }
        public string? EvidenciaObjectKey { get; set; }
        public string? EvidenciaUrl { get; set; }
        public Point? Ubicacion { get; set; }

        public Guid? AgendaGestionId { get; set; }

        public Guid? PagoId { get; set; }
        public Pago? Pago { get; set; }
    }
}
