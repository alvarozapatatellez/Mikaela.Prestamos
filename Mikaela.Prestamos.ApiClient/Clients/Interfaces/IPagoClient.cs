using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Interfaces
{
    public interface IPagoClient
    {
        Task<ApiResponse<List<PagoDto>>> GetByPrestamoAsync(Guid prestamoId, CancellationToken ct = default);
        Task<ApiResponse<PagoDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse<PagoResultDto>> RegistrarAsync(CreatePagoRequest request, CancellationToken ct = default);
    }
}