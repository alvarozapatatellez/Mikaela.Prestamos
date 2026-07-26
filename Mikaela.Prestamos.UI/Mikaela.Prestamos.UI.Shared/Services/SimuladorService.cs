using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class SimuladorService : ISimuladorService
    {
        private readonly IApiService _api;
        public SimuladorService(IApiService api) => _api = api;

        public async Task<SimuladorCuotaResponse> CalcularAsync(SimuladorCuotaRequest request)
        {
            var resultado = await _api.PostAsync<SimuladorCuotaResponse>("simulador/calcular", request);
            return resultado ?? new SimuladorCuotaResponse();
        }
    }
}
