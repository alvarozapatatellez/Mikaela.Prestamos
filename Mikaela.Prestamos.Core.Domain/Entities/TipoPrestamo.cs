using Mikaela.Prestamos.Core.Domain.Catalogos;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class TipoPrestamo : CatalogoBase
    {
        public decimal TasaDefecto { get; set; }
        public int PlazoMaximoMeses { get; set; }
    }
}
