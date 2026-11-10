using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    /// <summary>
    /// Directorio de gestores de cobranza vinculados a un usuario real de Auth.
    /// La capa Api lo implementa porque es la única que puede consultar Auth.
    /// </summary>
    public interface IGestorDirectorio
    {
        Task<IReadOnlyList<CarteraGestorDisponibleDto>> ObtenerDisponiblesAsync(CancellationToken cancellationToken = default);
    }
}
