using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IActividadesService
    {
        Task<List<TipoGestionDto>> GetAllAsync();
        Task<TipoGestionDto?> GetByIdAsync(Guid id);
        Task<TipoGestionDto?> CreateAsync(CreateTipoGestionRequest request);
        Task<TipoGestionDto?> UpdateAsync(Guid id, UpdateTipoGestionRequest request);
        Task<bool> DeleteAsync(Guid id);
    }
}
