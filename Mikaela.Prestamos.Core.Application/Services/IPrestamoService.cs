using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IPrestamoService
    {
        Task<List<PrestamoListDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<PrestamoListPagedDto> GetAllPagedAsync(PrestamoFiltrosDto filtros, CancellationToken cancellationToken = default);
        Task<PrestamoDetalleDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PrestamoDetalleDto?> GetDetalleResumenAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<PrestamoListDto>> GetByClienteAsync(Guid clienteId, CancellationToken cancellationToken = default);
        Task<PrestamoDetalleDto?> AssignGestorAsync(Guid id, string gestorId, CancellationToken cancellationToken = default);
        Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PrestamoDetalleDto?> RecalcularPlanPagoAsync(Guid id, List<int>? diasExcluidos = null, bool limpiarDiasPropios = false, CancellationToken cancellationToken = default);
        Task<PrestamoDetalleDto?> GenerarContratoAsync(Guid id, CancellationToken cancellationToken = default);
        Task<(int Actualizados, int Creados)> RegenerarContratosMasivoAsync(CancellationToken cancellationToken = default);
        Task<SolicitudCreditoDto?> RefinanciarAsync(Guid prestamoId, CrearRefinanciacionRequest request, string userId, CancellationToken cancellationToken = default);
    }
}
