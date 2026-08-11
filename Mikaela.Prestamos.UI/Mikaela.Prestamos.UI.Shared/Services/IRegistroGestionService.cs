using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IRegistroGestionService
    {
        Task<RegistroGestionDto?> CreateAsync(CreateRegistroGestionRequest request);
        Task<List<RegistroGestionDto>> GetByGestorAsync(string gestorId, DateTime? desde = null, DateTime? hasta = null);
    }
}
