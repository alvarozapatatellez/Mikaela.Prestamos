using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using NetTopologySuite.Geometries;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class SolicitudPrestamo : TenantEntity
    {
        public Guid ClienteId { get; set; }
        public Cliente Cliente { get; set; } = null!;

        public Guid TipoPrestamoId { get; set; }
        public TipoPrestamo TipoPrestamo { get; set; } = null!;

        public decimal MontoSolicitado { get; set; }
        public int PlazoMeses { get; set; }
        public decimal TasaInteres { get; set; }
        public string? Descripcion { get; set; }
        public Guid MonedaId { get; set; }
        public Moneda Moneda { get; set; } = null!;

        public Guid EstadoId { get; set; }
        public EstadoSolicitud Estado { get; set; } = null!;

        public Point? Ubicacion { get; set; }

        public string? GestorId { get; set; }

        public Prestamo? Prestamo { get; set; }
    }
}
