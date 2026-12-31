using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Decorador de IPrestamoService para MAUI. Sirve el detalle del préstamo desde SQLite
    /// (PrestamosLocal + plan de pagos) cuando no hay conexión, y refresca el caché local
    /// cuando hay red.
    /// </summary>
    public class OfflinePrestamoService : IPrestamoService
    {
        private readonly PrestamoService _api;
        private readonly ILocalRutaVisitaService _local;
        private readonly IConnectivityMonitor _connectivity;

        public OfflinePrestamoService(
            PrestamoService api,
            ILocalRutaVisitaService local,
            IConnectivityMonitor connectivity)
        {
            _api = api;
            _local = local;
            _connectivity = connectivity;
        }

        public async Task<PrestamoDetalleDto?> GetByIdAsync(Guid id)
        {
            if (_connectivity.IsOnline)
            {
                try
                {
                    var dto = await _api.GetByIdAsync(id);
                    if (dto is not null)
                    {
                        try { await _local.GuardarPrestamoAsync(PrestamoLocalMapper.FromDto(dto)); }
                        catch { }
                        return dto;
                    }
                }
                catch
                {
                    // Sin respuesta del servidor: se resuelve desde SQLite.
                }
            }

            var local = await _local.GetPrestamoByServerIdAsync(id);
            return local is null ? null : PrestamoLocalMapper.ToDetalleDto(local);
        }

        public async Task<List<PrestamoListDto>> GetAllAsync()
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Listar préstamos requiere conexión en este momento.");
            return await _api.GetAllAsync();
        }

        public async Task<PrestamoListPagedDto?> GetAllPagedAsync(string? buscar = null, Guid? estadoId = null, int page = 1, int pageSize = 20)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Listar préstamos requiere conexión en este momento.");
            return await _api.GetAllPagedAsync(buscar, estadoId, page, pageSize);
        }

        public async Task<List<PrestamoListDto>> GetByClienteAsync(Guid clienteId)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Consultar préstamos del cliente requiere conexión en este momento.");
            return await _api.GetByClienteAsync(clienteId);
        }

        public Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Asignar gestor requiere conexión en este momento.");
            return _api.AssignGestorAsync(id, request);
        }

        public Task<bool> CancelAsync(Guid id)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Cancelar un préstamo requiere conexión en este momento.");
            return _api.CancelAsync(id);
        }

        public Task<PrestamoDetalleDto?> RecalcularPlanPagoAsync(Guid id, List<int>? diasExcluidos = null, bool usarParametroGeneral = false)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Recalcular el plan de pagos requiere conexión en este momento.");
            return _api.RecalcularPlanPagoAsync(id, diasExcluidos, usarParametroGeneral);
        }

        public Task<PrestamoDetalleDto?> GenerarContratoAsync(Guid id)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Generar el contrato requiere conexión en este momento.");
            return _api.GenerarContratoAsync(id);
        }

        public Task<RegenerarContratosResultado?> RegenerarContratosMasivoAsync()
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Regenerar contratos requiere conexión en este momento.");
            return _api.RegenerarContratosMasivoAsync();
        }

        public Task<SolicitudCreditoDto?> RefinanciarAsync(Guid id, CrearRefinanciacionRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Refinanciar un préstamo requiere conexión en este momento.");
            return _api.RefinanciarAsync(id, request);
        }
    }
}