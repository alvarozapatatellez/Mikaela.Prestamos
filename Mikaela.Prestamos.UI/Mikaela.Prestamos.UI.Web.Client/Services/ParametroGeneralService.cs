using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class ParametroGeneralService : IParametroGeneralService
    {
        private readonly IApiService _api;
        public ParametroGeneralService(IApiService api) => _api = api;

        public Task<List<ParametroGeneralDto>> GetAllAsync() => _api.GetListAsync<ParametroGeneralDto>("parametros");
        public Task<ParametroGeneralDto?> GetByClaveAsync(string clave) => _api.GetAsync<ParametroGeneralDto>($"parametros/{clave}");
        public Task<ParametroGeneralDto?> CreateAsync(CreateParametroRequest request) => _api.PostAsync<ParametroGeneralDto>("parametros", request);
        public Task<ParametroGeneralDto?> UpdateAsync(string clave, UpdateParametroRequest request) => _api.PutAsync<ParametroGeneralDto>($"parametros/{clave}", request);
    }
}