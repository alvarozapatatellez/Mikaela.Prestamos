using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IPagoService
    {
        Task<List<PagoDto>> GetByPrestamoAsync(Guid prestamoId);
        Task<PagoDto?> GetByIdAsync(Guid id);
        Task<PagoResultDto?> RegistrarAsync(CreatePagoRequest request);
    }
}