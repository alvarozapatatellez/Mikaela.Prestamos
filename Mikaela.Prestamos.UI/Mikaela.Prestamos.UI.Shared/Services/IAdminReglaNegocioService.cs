using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IAdminReglaNegocioService
    {
        Task<List<ReglaNegocioClasificacionDto>> GetByCategoriaAsync(string categoria);
        Task<ReglaNegocioClasificacionDto?> GetByIdAsync(Guid id);
        Task<ReglaNegocioClasificacionDto?> CreateAsync(CreateReglaNegocioClasificacionRequest request);
        Task<ReglaNegocioClasificacionDto?> UpdateAsync(Guid id, UpdateReglaNegocioClasificacionRequest request);
        Task<bool> DeleteAsync(Guid id);
    }
}
