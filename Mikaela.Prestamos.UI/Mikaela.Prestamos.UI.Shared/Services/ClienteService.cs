using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class ClienteService : IClienteService
    {
        private readonly IApiService _api;
        public ClienteService(IApiService api) => _api = api;

        public Task<List<ClienteDto>> GetAllAsync() => _api.GetListAsync<ClienteDto>("clientes");

        public async Task<ClienteListPagedDto?> GetAllPagedAsync(string? buscar = null, string? gestorId = null, bool? activos = null, int page = 1, int pageSize = 20)
        {
            var query = new List<string>
            {
                $"page={page}",
                $"pageSize={pageSize}",
            };
            if (!string.IsNullOrWhiteSpace(buscar))
                query.Add($"buscar={Uri.EscapeDataString(buscar.Trim())}");
            if (!string.IsNullOrWhiteSpace(gestorId))
                query.Add($"gestorId={gestorId}");
            if (activos.HasValue)
                query.Add($"activos={activos.Value.ToString().ToLowerInvariant()}");

            return await _api.GetAsync<ClienteListPagedDto>($"clientes/paged?{string.Join("&", query)}");
        }

        public async Task<ClienteRecuperacionPagedDto?> GetRecuperacionCarteraAsync(string? buscar = null, string? gestorId = null, bool? conSaldo = null, int page = 1, int pageSize = 20)
        {
            var query = new List<string>
            {
                $"page={page}",
                $"pageSize={pageSize}",
            };
            if (!string.IsNullOrWhiteSpace(buscar))
                query.Add($"buscar={Uri.EscapeDataString(buscar.Trim())}");
            if (!string.IsNullOrWhiteSpace(gestorId))
                query.Add($"gestorId={gestorId}");
            if (conSaldo.HasValue)
                query.Add($"conSaldo={conSaldo.Value.ToString().ToLowerInvariant()}");

            return await _api.GetAsync<ClienteRecuperacionPagedDto>($"clientes/recuperar-cartera?{string.Join("&", query)}");
        }

        public Task<bool> ReactivarAsync(Guid id) => _api.PostAsync<bool>($"clientes/{id}/reactivar", new { });

        public Task<ClienteDto?> GetByIdAsync(Guid id) => _api.GetAsync<ClienteDto>($"clientes/{id}");
        public Task<ClienteDto?> CreateAsync(CreateClienteRequest request) => _api.PostAsync<ClienteDto>("clientes", request);
        public Task<ClienteDto?> UpdateAsync(Guid id, UpdateClienteRequest request) => _api.PutAsync<ClienteDto>($"clientes/{id}", request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"clientes/{id}");
        public Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request) => _api.PostAsync<bool>($"clientes/{id}/assign", request);
    }
}
