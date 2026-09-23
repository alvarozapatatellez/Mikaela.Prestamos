using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ICarteraReportesService
    {
        Task<List<CarteraPorEstadoDto>> GetCarteraPorEstadoAsync();
        Task<List<MoraRangoDto>> GetMoraPorRangosAsync();
        Task<List<DesembolsoPagoPeriodoDto>> GetDesembolsosVsPagosAsync(DateOnly? desde, DateOnly? hasta);
        Task<VencimientoCarteraReporteDto?> GetVencimientoPorClientesAsync();
        Task<List<RankingGestorDto>> GetRankingGestoresAsync(DateOnly? desde, DateOnly? hasta);
        Task<List<CarteraPorGestorDto>> GetCarteraPorGestorAsync();
        Task<List<CobranzaDiariaDto>> GetCobranzaDiariaAsync(DateOnly fecha, string? gestorId);
    }
}