using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ISolicitudPrestamoService
    {
        Task<List<SolicitudPrestamoDto>> GetAllAsync();
        Task<SolicitudPrestamoDto?> GetByIdAsync(Guid id);
        Task<SolicitudPrestamoDto?> CreateAsync(CreateSolicitudRequest request);
        Task<SolicitudPrestamoDto?> UpdateAsync(Guid id, UpdateSolicitudRequest request);
        Task<SolicitudPrestamoDto?> SubmitAsync(Guid id);
        Task<PrestamoResultDto?> ApproveAsync(Guid id, AprobarSolicitudRequest request);
        Task<bool> RejectAsync(Guid id, RejectSolicitudRequest request);
        Task<bool> CancelAsync(Guid id);
        Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request);
    }
}