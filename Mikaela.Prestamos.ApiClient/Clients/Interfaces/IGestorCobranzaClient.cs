using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Interfaces
{
    public interface IGestorCobranzaClient
    {
        Task<ApiResponse<List<GestorCobranzaDto>>> GetAllAsync(CancellationToken ct = default);
        Task<ApiResponse<GestorCobranzaDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse<GestorCobranzaDto>> CreateAsync(CreateGestorCobranzaRequest request, CancellationToken ct = default);
        Task<ApiResponse<GestorCobranzaDto>> CreateWithUserAsync(CreateGestorWithUserRequest request, CancellationToken ct = default);
        Task<ApiResponse<GestorCobranzaDto>> UpdateAsync(Guid id, UpdateGestorCobranzaRequest request, CancellationToken ct = default);
        Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}