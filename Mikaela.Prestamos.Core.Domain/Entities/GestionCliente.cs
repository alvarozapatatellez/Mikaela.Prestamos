using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using NetTopologySuite.Geometries;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class GestionCliente : TenantEntity
    {
        public Guid ClienteId { get; set; }
        public Cliente Cliente { get; set; } = null!;

        public Guid? PrestamoId { get; set; }
        public Prestamo? Prestamo { get; set; }

        public Guid TipoGestionId { get; set; }
        public TipoGestion TipoGestion { get; set; } = null!;

        public Guid EstadoId { get; set; }
        public EstadoGestionCliente Estado { get; set; } = null!;

        public string GestorId { get; set; } = string.Empty;
        public string? GestorNombre { get; set; }

        public DateTime FechaProgramada { get; set; }
        public DateTime? FechaAsignacion { get; set; }
        public DateTime? FechaEjecucion { get; set; }

        public string? Direccion { get; set; }
        public Point? Ubicacion { get; set; }
        public string? Notas { get; set; }
        public int Prioridad { get; set; }
    }
}
