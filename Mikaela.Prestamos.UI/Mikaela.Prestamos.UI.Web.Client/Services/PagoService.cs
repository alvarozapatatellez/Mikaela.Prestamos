using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class PagoService : IPagoService
    {
        private readonly IApiService _api;
        public PagoService(IApiService api) => _api = api;

        public Task<List<PagoDto>> GetByPrestamoAsync(Guid prestamoId) => _api.GetListAsync<PagoDto>($"pagos/prestamo/{prestamoId}");
        public Task<PagoDto?> GetByIdAsync(Guid id) => _api.GetAsync<PagoDto>($"pagos/{id}");
        public Task<PagoResultDto?> RegistrarAsync(CreatePagoRequest request) => _api.PostAsync<PagoResultDto>("pagos/registrar", request);
    }
}