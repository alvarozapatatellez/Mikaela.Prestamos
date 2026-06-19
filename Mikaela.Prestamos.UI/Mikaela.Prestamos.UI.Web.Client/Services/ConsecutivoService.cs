using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class ConsecutivoService : IConsecutivoService
    {
        private readonly IApiService _api;
        public ConsecutivoService(IApiService api) => _api = api;

        public Task<List<ConsecutivoDto>> GetAllAsync() => _api.GetListAsync<ConsecutivoDto>("consecutivos");
        public Task<ConsecutivoDto?> GetByIdAsync(Guid id) => _api.GetAsync<ConsecutivoDto>($"consecutivos/{id}");
        public Task<ConsecutivoDto?> CreateAsync(CreateConsecutivoRequest request) => _api.PostAsync<ConsecutivoDto>("consecutivos", request);
        public Task<ConsecutivoDto?> UpdateAsync(Guid id, UpdateConsecutivoRequest request) => _api.PutAsync<ConsecutivoDto>($"consecutivos/{id}", request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"consecutivos/{id}");
    }
}
