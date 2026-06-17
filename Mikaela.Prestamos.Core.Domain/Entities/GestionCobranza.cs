using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class GestionCobranza : TenantEntity
    {
        public Guid PrestamoId { get; set; }
        public Prestamo Prestamo { get; set; } = null!;

        public string GestorId { get; set; } = string.Empty;
        public string? GestorNombre { get; set; }

        public Guid? GestorCobranzaId { get; set; }
        public GestorCobranza? GestorCobranza { get; set; }

        public Guid EstadoId { get; set; }
        public EstadoGestionCobranza Estado { get; set; } = null!;

        public DateTime? FechaAsignacion { get; set; }
        public string? Notas { get; set; }

        public ICollection<RegistroGestion> Registros { get; set; } = new List<RegistroGestion>();
        public ICollection<AgendaGestion> Agendas { get; set; } = new List<AgendaGestion>();
    }
}
