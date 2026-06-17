using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Catalogos;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class RegistroAcceso : TenantEntity
    {
        public string UsuarioId { get; set; } = string.Empty;
        public DateTime FechaAcceso { get; set; }
        public string? DireccionIP { get; set; }

        public Guid TipoAccesoId { get; set; }
        public TipoAcceso TipoAcceso { get; set; } = null!;
    }
}
