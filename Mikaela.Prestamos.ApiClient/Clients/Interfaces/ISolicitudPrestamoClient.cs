using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Interfaces
{
    public interface ISolicitudPrestamoClient
    {
        Task<ApiResponse<List<SolicitudPrestamoDto>>> GetAllAsync(CancellationToken ct = default);
        Task<ApiResponse<SolicitudPrestamoDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse<SolicitudPrestamoDto>> CreateAsync(CreateSolicitudRequest request, CancellationToken ct = default);
        Task<ApiResponse<SolicitudPrestamoDto>> UpdateAsync(Guid id, UpdateSolicitudRequest request, CancellationToken ct = default);
        Task<ApiResponse<SolicitudPrestamoDto>> SubmitAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse<PrestamoResultDto>> ApproveAsync(Guid id, AprobarSolicitudRequest request, CancellationToken ct = default);
        Task<ApiResponse> RejectAsync(Guid id, RejectSolicitudRequest request, CancellationToken ct = default);
        Task<ApiResponse> CancelAsync(Guid id, CancellationToken ct = default);
    }
}