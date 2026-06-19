using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Catalogos
{
    public abstract class CatalogoBase : TenantEntity
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
    }
}
