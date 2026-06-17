using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Interfaces
{
    public interface ITipoCambioClient
    {
        Task<ApiResponse<List<TipoCambioDto>>> GetAllAsync(CancellationToken ct = default);
        Task<ApiResponse<TipoCambioDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse<TipoCambioDto>> CreateAsync(CreateTipoCambioRequest request, CancellationToken ct = default);
        Task<ApiResponse<TipoCambioDto>> UpdateAsync(Guid id, UpdateTipoCambioRequest request, CancellationToken ct = default);
        Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse<ConversionResultDto>> ConvertAsync(ConversionRequest request, CancellationToken ct = default);
    }
}