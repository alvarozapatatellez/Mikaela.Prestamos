using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IClienteService
    {
        Task<List<ClienteDto>> GetAllAsync();
        Task<ClienteListPagedDto?> GetAllPagedAsync(string? buscar = null, string? gestorId = null, bool? activos = null, int page = 1, int pageSize = 20);
        Task<ClienteRecuperacionPagedDto?> GetRecuperacionCarteraAsync(string? buscar = null, string? gestorId = null, bool? conSaldo = null, int page = 1, int pageSize = 20);
        Task<bool> ReactivarAsync(Guid id);
        Task<ClienteDto?> GetByIdAsync(Guid id);
        Task<ClienteDto?> CreateAsync(CreateClienteRequest request);
        Task<ClienteDto?> UpdateAsync(Guid id, UpdateClienteRequest request);
        Task<bool> DeleteAsync(Guid id);
        Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request);
    }
}