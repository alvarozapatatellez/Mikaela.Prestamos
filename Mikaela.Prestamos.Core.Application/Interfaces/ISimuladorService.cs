using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface ISimuladorService
    {
        Task<SimuladorCuotaResponse> CalcularAsync(SimuladorCuotaRequest request, CancellationToken cancellationToken = default);
    }
}
