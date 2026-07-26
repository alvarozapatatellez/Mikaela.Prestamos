using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IGestorCobranzaService
    {
        Task<List<GestorCobranzaDto>> GetAllAsync();
        Task<GestorCobranzaDto?> GetByIdAsync(Guid id);
        Task<GestorCobranzaDto?> CreateAsync(CreateGestorCobranzaRequest request);
        Task<GestorCobranzaDto?> CreateWithUserAsync(CreateGestorWithUserRequest request);
        Task<GestorCobranzaDto?> UpdateAsync(Guid id, UpdateGestorCobranzaRequest request);
        Task<bool> DeleteAsync(Guid id);
    }
}