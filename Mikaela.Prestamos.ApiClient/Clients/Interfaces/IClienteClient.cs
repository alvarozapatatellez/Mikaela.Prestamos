using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Interfaces
{
    public interface IClienteClient
    {
        Task<ApiResponse<List<ClienteDto>>> GetAllAsync(CancellationToken ct = default);
        Task<ApiResponse<ClienteDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse<ClienteDto>> CreateAsync(CreateClienteRequest request, CancellationToken ct = default);
        Task<ApiResponse<ClienteDto>> UpdateAsync(Guid id, UpdateClienteRequest request, CancellationToken ct = default);
        Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}