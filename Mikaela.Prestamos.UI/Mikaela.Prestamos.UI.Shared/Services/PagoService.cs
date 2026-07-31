using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class PagoService : IPagoService
    {
        private readonly IApiService _api;
        public PagoService(IApiService api) => _api = api;

        public Task<List<PagoDto>> GetByPrestamoAsync(Guid prestamoId) => _api.GetListAsync<PagoDto>($"pagos/prestamo/{prestamoId}");
        public Task<PagoDto?> GetByIdAsync(Guid id) => _api.GetAsync<PagoDto>($"pagos/{id}");
        public Task<PagoResultDto?> RegistrarAsync(CreatePagoRequest request) => _api.PostAsync<PagoResultDto>("pagos/registrar", request);
        public Task<AnularPagoResultDto?> AnularAsync(Guid pagoId, string motivo) =>
            _api.PostAsync<AnularPagoResultDto>($"pagos/{pagoId}/anular", new AnularPagoRequest { Motivo = motivo });
        public Task<ReciboPagoResultDto?> GetReciboHtmlAsync(Guid pagoId) => _api.GetAsync<ReciboPagoResultDto>($"pagos/{pagoId}/recibo");
    }
}