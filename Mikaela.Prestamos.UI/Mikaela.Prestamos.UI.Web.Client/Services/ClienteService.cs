using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class ClienteService : IClienteService
    {
        private readonly IApiService _api;
        public ClienteService(IApiService api) => _api = api;

        public Task<List<ClienteDto>> GetAllAsync() => _api.GetListAsync<ClienteDto>("clientes");
        public Task<ClienteDto?> GetByIdAsync(Guid id) => _api.GetAsync<ClienteDto>($"clientes/{id}");
        public Task<ClienteDto?> CreateAsync(CreateClienteRequest request) => _api.PostAsync<ClienteDto>("clientes", request);
        public Task<ClienteDto?> UpdateAsync(Guid id, UpdateClienteRequest request) => _api.PutAsync<ClienteDto>($"clientes/{id}", request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"clientes/{id}");
    }
}