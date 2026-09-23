using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface ICarteraReportesService
    {
        Task<List<CarteraPorEstadoDto>> GetCarteraPorEstadoAsync(CancellationToken cancellationToken = default);

        Task<List<MoraRangoDto>> GetMoraPorRangosAsync(CancellationToken cancellationToken = default);

        Task<List<DesembolsoPagoPeriodoDto>> GetDesembolsosVsPagosAsync(
            DateOnly? fechaDesde, DateOnly? fechaHasta, CancellationToken cancellationToken = default);

        Task<VencimientoCarteraReporteDto> GetVencimientoPorClientesAsync(CancellationToken cancellationToken = default);

        Task<List<RankingGestorDto>> GetRankingGestoresAsync(
            DateOnly? fechaDesde, DateOnly? fechaHasta, CancellationToken cancellationToken = default);

        Task<List<CarteraPorGestorDto>> GetCarteraPorGestorAsync(CancellationToken cancellationToken = default);

        Task<List<CobranzaDiariaDto>> GetCobranzaDiariaAsync(
            DateOnly fecha, string? gestorId, CancellationToken cancellationToken = default);
    }
}
