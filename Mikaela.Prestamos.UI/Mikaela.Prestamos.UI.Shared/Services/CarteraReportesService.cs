using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class CarteraReportesService : ICarteraReportesService
    {
        private readonly IApiService _api;

        public CarteraReportesService(IApiService api) => _api = api;

        public Task<List<CarteraPorEstadoDto>> GetCarteraPorEstadoAsync()
            => _api.GetListAsync<CarteraPorEstadoDto>("carterareportes/por-estado");

        public Task<List<MoraRangoDto>> GetMoraPorRangosAsync()
            => _api.GetListAsync<MoraRangoDto>("carterareportes/mora-por-rangos");

        public Task<List<DesembolsoPagoPeriodoDto>> GetDesembolsosVsPagosAsync(DateOnly? desde, DateOnly? hasta)
        {
            var query = new List<string>();
            if (desde.HasValue) query.Add($"desde={desde.Value:yyyy-MM-dd}");
            if (hasta.HasValue) query.Add($"hasta={hasta.Value:yyyy-MM-dd}");
            var qs = query.Count > 0 ? "?" + string.Join("&", query) : "";
            return _api.GetListAsync<DesembolsoPagoPeriodoDto>($"carterareportes/desembolsos-vs-pagos{qs}");
        }

        public Task<VencimientoCarteraReporteDto?> GetVencimientoPorClientesAsync()
            => _api.GetAsync<VencimientoCarteraReporteDto>("carterareportes/vencimiento-por-clientes");

        public Task<List<RankingGestorDto>> GetRankingGestoresAsync(DateOnly? desde, DateOnly? hasta)
        {
            var query = new List<string>();
            if (desde.HasValue) query.Add($"desde={desde.Value:yyyy-MM-dd}");
            if (hasta.HasValue) query.Add($"hasta={hasta.Value:yyyy-MM-dd}");
            var qs = query.Count > 0 ? "?" + string.Join("&", query) : "";
            return _api.GetListAsync<RankingGestorDto>($"carterareportes/ranking-gestores{qs}");
        }

        public Task<List<CarteraPorGestorDto>> GetCarteraPorGestorAsync()
            => _api.GetListAsync<CarteraPorGestorDto>("carterareportes/cartera-por-gestor");

        public Task<List<CobranzaDiariaDto>> GetCobranzaDiariaAsync(DateOnly fecha, string? gestorId)
        {
            var query = new List<string> { $"fecha={fecha:yyyy-MM-dd}" };
            if (!string.IsNullOrWhiteSpace(gestorId))
                query.Add($"gestorId={Uri.EscapeDataString(gestorId)}");
            return _api.GetListAsync<CobranzaDiariaDto>($"carterareportes/cobranza-diaria?{string.Join("&", query)}");
        }
    }
}