using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class RutaVisita : TenantEntity
    {
        public string GestorId { get; set; } = string.Empty;
        public string? Nombre { get; set; }
        public DateOnly Fecha { get; set; }

        public Guid EstadoRutaId { get; set; }
        public EstadoRuta EstadoRuta { get; set; } = null!;

        public bool EsRutaCobroAutomatica { get; set; }

        public ICollection<AgendaGestion> Visitas { get; set; } = new List<AgendaGestion>();
    }
}
