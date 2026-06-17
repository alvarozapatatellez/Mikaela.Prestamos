using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class PrestamoService : IPrestamoService
    {
        private readonly IApiService _api;
        public PrestamoService(IApiService api) => _api = api;

        public Task<List<PrestamoListDto>> GetAllAsync() => _api.GetListAsync<PrestamoListDto>("prestamos");
        public Task<PrestamoDetalleDto?> GetByIdAsync(Guid id) => _api.GetAsync<PrestamoDetalleDto>($"prestamos/{id}");
        public Task<List<PrestamoListDto>> GetByClienteAsync(Guid clienteId) => _api.GetListAsync<PrestamoListDto>($"prestamos/cliente/{clienteId}");
    }
}