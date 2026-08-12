using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface IIndicadoresService
    {
        Task<IndicadoresPorGestorDto> GetIndicadoresPorGestorAsync(
            Guid tenantId, DateOnly? fechaDesde, DateOnly? fechaHasta,
            CancellationToken cancellationToken = default);
    }
}
