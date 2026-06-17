using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Interfaces
{
    public interface IPrestamoClient
    {
        Task<ApiResponse<List<PrestamoListDto>>> GetAllAsync(CancellationToken ct = default);
        Task<ApiResponse<PrestamoDetalleDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse<List<PrestamoListDto>>> GetByClienteAsync(Guid clienteId, CancellationToken ct = default);
    }
}