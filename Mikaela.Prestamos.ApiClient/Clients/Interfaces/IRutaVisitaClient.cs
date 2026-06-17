using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Interfaces
{
    public interface IRutaVisitaClient
    {
        Task<ApiResponse<List<RutaVisitaDto>>> GetByGestorAsync(Guid gestorId, CancellationToken ct = default);
        Task<ApiResponse<List<RutaVisitaDto>>> GetByFechaAsync(DateTime fecha, CancellationToken ct = default);
        Task<ApiResponse<RutaVisitaDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse<RutaVisitaDto>> CreateAsync(CreateRutaVisitaRequest request, CancellationToken ct = default);
        Task<ApiResponse> IniciarRutaAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse> CompletarRutaAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse> CancelarRutaAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse> IniciarVisitaAsync(Guid agendaId, IniciarVisitaRequest request, CancellationToken ct = default);
        Task<ApiResponse> CompletarVisitaAsync(Guid agendaId, CompletarVisitaRequest request, CancellationToken ct = default);
        Task<ApiResponse> ConfirmarVisitaAsync(Guid agendaId, CancellationToken ct = default);
    }
}