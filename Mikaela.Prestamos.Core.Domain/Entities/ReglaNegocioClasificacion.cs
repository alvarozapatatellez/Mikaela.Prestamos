using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class ReglaNegocioClasificacion : TenantEntity
    {
        public Guid ClasificacionId { get; set; }
        public ClasificacionCliente Clasificacion { get; set; } = null!;

        public string Categoria { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;
        public string Valor { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
    }
}
