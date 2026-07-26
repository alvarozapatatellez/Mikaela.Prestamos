using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ISimuladorService
    {
        Task<SimuladorCuotaResponse> CalcularAsync(SimuladorCuotaRequest request);
    }
}
