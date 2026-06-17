using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class GestorCobranza : TenantEntity
    {
        public string AuthUserId { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }

        public ICollection<GestionCobranza> GestionesAsignadas { get; set; } = new List<GestionCobranza>();
        public ICollection<RutaVisita> RutasVisita { get; set; } = new List<RutaVisita>();
    }
}
