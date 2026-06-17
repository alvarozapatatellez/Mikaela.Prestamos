using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ITipoCambioService
    {
        Task<List<TipoCambioDto>> GetAllAsync();
        Task<TipoCambioDto?> GetByIdAsync(Guid id);
        Task<TipoCambioDto?> CreateAsync(CreateTipoCambioRequest request);
        Task<TipoCambioDto?> UpdateAsync(Guid id, UpdateTipoCambioRequest request);
        Task<bool> DeleteAsync(Guid id);
        Task<ConversionResultDto?> ConvertAsync(ConversionRequest request);
    }
}