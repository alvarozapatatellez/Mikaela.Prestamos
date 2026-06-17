using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Interfaces
{
    public interface IGestionCobranzaClient
    {
        Task<ApiResponse<List<GestionCobranzaDto>>> GetAllAsync(CancellationToken ct = default);
        Task<ApiResponse<GestionCobranzaDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<ApiResponse<List<GestionCobranzaDto>>> GetByGestorAsync(Guid gestorId, CancellationToken ct = default);
        Task<ApiResponse<List<GestionCobranzaDto>>> GetByPrestamoAsync(Guid prestamoId, CancellationToken ct = default);
        Task<ApiResponse<GestionCobranzaDto>> CreateAsync(CreateGestionCobranzaRequest request, CancellationToken ct = default);
        Task<ApiResponse> AsignarGestorAsync(Guid id, AsignarGestorRequest request, CancellationToken ct = default);
        Task<ApiResponse<List<RegistroGestionDto>>> GetRegistrosAsync(Guid gestionId, CancellationToken ct = default);
        Task<ApiResponse<RegistroGestionDto>> CreateRegistroAsync(Guid gestionId, CreateRegistroGestionRequest request, CancellationToken ct = default);
    }
}