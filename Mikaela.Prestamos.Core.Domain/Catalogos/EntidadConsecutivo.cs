using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Catalogos
{
    /// <summary>
    /// Catálogo de entidades o módulos que pueden tener su propio consecutivo.
    /// Ejemplos: Cliente, SolicitudCredito, Contrato, Prestamo.
    /// </summary>
    public class EntidadConsecutivo : BaseEntity
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int Orden { get; set; }
        public bool RequiereConsecutivo { get; set; } = true;
    }
}
