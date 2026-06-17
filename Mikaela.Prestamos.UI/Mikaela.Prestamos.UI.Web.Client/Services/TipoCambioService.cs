using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class TipoCambioService : ITipoCambioService
    {
        private readonly IApiService _api;
        public TipoCambioService(IApiService api) => _api = api;

        public Task<List<TipoCambioDto>> GetAllAsync() => _api.GetListAsync<TipoCambioDto>("tiposcambio");
        public Task<TipoCambioDto?> GetByIdAsync(Guid id) => _api.GetAsync<TipoCambioDto>($"tiposcambio/{id}");
        public Task<TipoCambioDto?> CreateAsync(CreateTipoCambioRequest request) => _api.PostAsync<TipoCambioDto>("tiposcambio", request);
        public Task<TipoCambioDto?> UpdateAsync(Guid id, UpdateTipoCambioRequest request) => _api.PutAsync<TipoCambioDto>($"tiposcambio/{id}", request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"tiposcambio/{id}");
        public Task<ConversionResultDto?> ConvertAsync(ConversionRequest request) => _api.PostAsync<ConversionResultDto>("tiposcambio/convertir", request);
    }
}