using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IRutaEstadisticasService
    {
        Task<RutasEstadisticasDto> GetEstadisticasAsync(CancellationToken cancellationToken = default);
        Task<List<VisitaActivaDto>> GetVisitasActivasAsync(CancellationToken cancellationToken = default);
        Task<RecorridoRutaDto?> GetRecorridoAsync(Guid rutaId, CancellationToken cancellationToken = default);
    }
}
