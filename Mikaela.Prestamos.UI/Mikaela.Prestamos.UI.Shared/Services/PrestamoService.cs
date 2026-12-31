using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class PrestamoService : IPrestamoService
    {
        private readonly IApiService _api;
        public PrestamoService(IApiService api) => _api = api;

        public Task<List<PrestamoListDto>> GetAllAsync() => _api.GetListAsync<PrestamoListDto>("prestamos");

        public async Task<PrestamoListPagedDto?> GetAllPagedAsync(string? buscar = null, Guid? estadoId = null, int page = 1, int pageSize = 20)
        {
            var query = new List<string>
            {
                $"page={page}",
                $"pageSize={pageSize}",
            };
            if (!string.IsNullOrWhiteSpace(buscar))
                query.Add($"buscar={Uri.EscapeDataString(buscar.Trim())}");
            if (estadoId.HasValue)
                query.Add($"estadoId={estadoId.Value}");

            return await _api.GetAsync<PrestamoListPagedDto>($"prestamos/paged?{string.Join("&", query)}");
        }
        public Task<PrestamoDetalleDto?> GetByIdAsync(Guid id) => _api.GetAsync<PrestamoDetalleDto>($"prestamos/{id}");
        public Task<List<PrestamoListDto>> GetByClienteAsync(Guid clienteId) => _api.GetListAsync<PrestamoListDto>($"prestamos/cliente/{clienteId}");
        public Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request) => _api.PostAsync<bool>($"prestamos/{id}/assign", request);
        public Task<bool> CancelAsync(Guid id) => _api.PostAsync<bool>($"prestamos/{id}/cancel", new { });
        /// <summary>
        /// Recalcula el plan de pago. Con diasExcluidos presente (aunque sea vacía) se fija
        /// como valor propio del préstamo; con usarParametroGeneral se borra el valor propio
        /// y el plan vuelve a seguir el parámetro Cartera.DiasNoCobro.
        /// </summary>
        public Task<PrestamoDetalleDto?> RecalcularPlanPagoAsync(Guid id, List<int>? diasExcluidos = null, bool usarParametroGeneral = false)
            => _api.PostAsync<PrestamoDetalleDto>($"prestamos/{id}/recalcular-plan", new { diasExcluidos, limpiarDiasPropios = usarParametroGeneral });
        public Task<PrestamoDetalleDto?> GenerarContratoAsync(Guid id)
            => _api.PostAsync<PrestamoDetalleDto>($"prestamos/{id}/generar-contrato", new { });
        public Task<RegenerarContratosResultado?> RegenerarContratosMasivoAsync()
            => _api.PostAsync<RegenerarContratosResultado>("prestamos/regenerar-contratos", new { });
        public Task<SolicitudCreditoDto?> RefinanciarAsync(Guid id, CrearRefinanciacionRequest request) => _api.PostAsync<SolicitudCreditoDto>($"prestamos/{id}/refinanciar", request);
    }
}
