using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IPrestamoService
    {
        Task<List<PrestamoListDto>> GetAllAsync();
        Task<PrestamoListPagedDto?> GetAllPagedAsync(string? buscar = null, Guid? estadoId = null, int page = 1, int pageSize = 20);
        Task<PrestamoDetalleDto?> GetByIdAsync(Guid id);
        Task<List<PrestamoListDto>> GetByClienteAsync(Guid clienteId);
        Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request);
        Task<bool> CancelAsync(Guid id);
        Task<PrestamoDetalleDto?> RecalcularPlanPagoAsync(Guid id, List<int>? diasExcluidos = null, bool usarParametroGeneral = false);
        Task<PrestamoDetalleDto?> GenerarContratoAsync(Guid id);
        Task<RegenerarContratosResultado?> RegenerarContratosMasivoAsync();
        Task<SolicitudCreditoDto?> RefinanciarAsync(Guid id, CrearRefinanciacionRequest request);
    }
}