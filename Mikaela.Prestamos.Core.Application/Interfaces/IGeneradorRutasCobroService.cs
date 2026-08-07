using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface IGeneradorRutasCobroService
    {
        Task<List<RutaCobroSugeridaDto>> ObtenerSugerenciasAsync(Guid tenantId, DateOnly fecha, CancellationToken cancellationToken = default);
        Task<List<RutaVisitaDto>> GenerarAsync(Guid tenantId, DateOnly fecha, string userId, CancellationToken cancellationToken = default);
        Task<string> ObtenerHoraGeneracionAsync(Guid tenantId, CancellationToken cancellationToken = default);
        Task<int> CerrarRutasVencidasAsync(Guid tenantId, DateOnly fecha, string userId, CancellationToken cancellationToken = default);
    }
}
