using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IClienteService
    {
        Task<List<ClienteDto>> GetAllAsync();
        Task<ClienteDto?> GetByIdAsync(Guid id);
        Task<ClienteDto?> CreateAsync(CreateClienteRequest request);
        Task<ClienteDto?> UpdateAsync(Guid id, UpdateClienteRequest request);
        Task<bool> DeleteAsync(Guid id);
        Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request);
    }
}