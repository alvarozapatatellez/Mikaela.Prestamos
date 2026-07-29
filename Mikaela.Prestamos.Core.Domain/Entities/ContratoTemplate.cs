using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class ContratoTemplate : TenantEntity
    {
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string TipoContrato { get; set; } = string.Empty;
        public string ContenidoPlantilla { get; set; } = string.Empty;
        public bool EstaActiva { get; set; } = true;
        public int Orden { get; set; } = 0;
    }
}