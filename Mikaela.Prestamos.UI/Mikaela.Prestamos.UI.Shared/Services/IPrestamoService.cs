using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IPrestamoService
    {
        Task<List<PrestamoListDto>> GetAllAsync();
        Task<PrestamoDetalleDto?> GetByIdAsync(Guid id);
        Task<List<PrestamoListDto>> GetByClienteAsync(Guid clienteId);
        Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request);
        Task<bool> CancelAsync(Guid id);
        Task<PrestamoDetalleDto?> RecalcularPlanPagoAsync(Guid id, List<int>? diasExcluidos = null, bool usarParametroGeneral = false);
        Task<SolicitudCreditoDto?> RefinanciarAsync(Guid id, CrearRefinanciacionRequest request);
    }
}