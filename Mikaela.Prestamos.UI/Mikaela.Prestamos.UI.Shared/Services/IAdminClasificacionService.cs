using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IAdminClasificacionService
    {
        Task<List<ClasificacionDto>> GetAllAsync();
        Task<ClasificacionDto?> GetByIdAsync(Guid id);
        Task<ClasificacionDto?> CreateAsync(CreateClasificacionRequest request);
        Task<ClasificacionDto?> UpdateAsync(Guid id, UpdateClasificacionRequest request);
        Task<bool> DeleteAsync(Guid id);
    }
}
