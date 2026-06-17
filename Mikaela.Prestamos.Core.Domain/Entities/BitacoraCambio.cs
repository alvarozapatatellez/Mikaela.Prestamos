using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class BitacoraCambio : TenantEntity
    {
        public string Entidad { get; set; } = string.Empty;
        public string EntidadId { get; set; } = string.Empty;
        public string Accion { get; set; } = string.Empty;
        public string UsuarioId { get; set; } = string.Empty;
        public string? Cambios { get; set; }
        public string? DireccionIP { get; set; }
    }
}
