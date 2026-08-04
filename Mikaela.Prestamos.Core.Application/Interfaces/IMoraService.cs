using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface IMoraService
    {
        Task<int> VerificarMoraAsync(CancellationToken cancellationToken = default);
        Task<List<CuotaProximaMoraDto>> ObtenerCuotasProximasMoraAsync(bool verTodas, IReadOnlyCollection<string> gestorIds, CancellationToken cancellationToken = default);
    }
}
