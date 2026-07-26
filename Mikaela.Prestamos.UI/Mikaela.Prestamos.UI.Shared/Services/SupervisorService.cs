using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class SupervisorService : ISupervisorService
    {
        private readonly IApiService _api;
        public SupervisorService(IApiService api) => _api = api;

        public Task<List<SupervisorDto>> GetAllAsync() => _api.GetListAsync<SupervisorDto>("supervisores");
        public async Task<SupervisorDto?> GetByIdAsync(Guid id) => await _api.GetAsync<SupervisorDto>($"supervisores/{id}");
        public async Task<SupervisorDto> CreateAsync(CreateSupervisorRequest request) => (await _api.PostAsync<SupervisorDto>("supervisores", request))!;
        public async Task<SupervisorDto> CreateWithUserAsync(CreateSupervisorWithUserRequest request) => (await _api.PostAsync<SupervisorDto>("supervisores/with-user", request))!;
        public async Task<SupervisorDto> UpdateAsync(Guid id, UpdateSupervisorRequest request) => (await _api.PutAsync<SupervisorDto>($"supervisores/{id}", request))!;
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"supervisores/{id}");
    }
}
