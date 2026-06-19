using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IConsecutivoService
    {
        Task<List<ConsecutivoDto>> GetAllAsync();
        Task<ConsecutivoDto?> GetByIdAsync(Guid id);
        Task<ConsecutivoDto?> CreateAsync(CreateConsecutivoRequest request);
        Task<ConsecutivoDto?> UpdateAsync(Guid id, UpdateConsecutivoRequest request);
        Task<bool> DeleteAsync(Guid id);
    }
}
