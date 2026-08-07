using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IGestionClienteService
    {
        Task<List<GestionClienteDto>> GetAllAsync();
        Task<GestionClienteDto?> GetByIdAsync(Guid id);
        Task<List<GestionClienteDto>> GetByGestorAsync(string gestorId);
        Task<GestionClienteDto?> CreateAsync(CreateGestionClienteRequest request);
    }
}
