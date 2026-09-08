using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class CierreDiarioService : ICierreDiarioService
    {
        private readonly IApiService _api;
        public CierreDiarioService(IApiService api) => _api = api;

        public Task<CierreDiarioDto?> UpsertAsync(UpsertCierreDiarioRequest request)
            => _api.PostAsync<CierreDiarioDto>("cierresdiarios", request);

        public Task<List<CierreDiarioDto>> GetByGestorAsync(string gestorId, DateTime? desde = null, DateTime? hasta = null)
        {
            var query = $"cierresdiarios/gestor/{Uri.EscapeDataString(gestorId)}";
            var partes = new List<string>();
            if (desde.HasValue) partes.Add($"desde={Uri.EscapeDataString(desde.Value.ToString("O"))}");
            if (hasta.HasValue) partes.Add($"hasta={Uri.EscapeDataString(hasta.Value.ToString("O"))}");
            if (partes.Count > 0) query += "?" + string.Join("&", partes);
            return _api.GetListAsync<CierreDiarioDto>(query);
        }

        public Task<List<CierreDiarioDto>> GetByRangoAsync(DateTime desde, DateTime hasta)
        {
            var query = $"cierresdiarios/rango?desde={Uri.EscapeDataString(desde.ToString("O"))}&hasta={Uri.EscapeDataString(hasta.ToString("O"))}";
            return _api.GetListAsync<CierreDiarioDto>(query);
        }

        public Task<List<ResumenCierreMensualDto>> ResumenMensualAsync(int anio, int mes, string? gestorId = null)
        {
            var query = $"cierresdiarios/resumen-mensual?anio={anio}&mes={mes}";
            if (!string.IsNullOrWhiteSpace(gestorId)) query += $"&gestorId={Uri.EscapeDataString(gestorId)}";
            return _api.GetListAsync<ResumenCierreMensualDto>(query);
        }
    }
}
