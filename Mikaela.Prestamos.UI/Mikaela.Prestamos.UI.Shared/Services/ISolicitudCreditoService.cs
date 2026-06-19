using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ISolicitudCreditoService
    {
        Task<List<SolicitudCreditoDto>> GetAllAsync();
        Task<SolicitudCreditoDto?> GetByIdAsync(Guid id);
        Task<SolicitudCreditoDto?> CreateAsync(CreateSolicitudCreditoRequest request);
        Task<SolicitudCreditoDto?> UpdateAsync(Guid id, UpdateSolicitudCreditoRequest request);
        Task<SolicitudCreditoDto?> SubmitAsync(Guid id);
        Task<PrestamoResultDto?> ApproveAsync(Guid id, AprobarSolicitudCreditoRequest request);
        Task<bool> RejectAsync(Guid id, RejectSolicitudCreditoRequest request);
        Task<bool> CancelAsync(Guid id);
    }
}
