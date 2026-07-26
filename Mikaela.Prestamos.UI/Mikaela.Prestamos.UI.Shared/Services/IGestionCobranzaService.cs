using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IGestionCobranzaService
    {
        Task<List<GestionCobranzaDto>> GetAllAsync();
        Task<GestionCobranzaDto?> GetByIdAsync(Guid id);
        Task<List<GestionCobranzaDto>> GetByGestorAsync(string gestorId);
        Task<List<GestionCobranzaDto>> GetByPrestamoAsync(Guid prestamoId);
        Task<GestionCobranzaDto?> CreateAsync(CreateGestionCobranzaRequest request);
        Task<bool> AsignarGestorAsync(Guid id, AsignarGestorRequest request);
        Task<List<RegistroGestionDto>> GetRegistrosAsync(Guid gestionId);
        Task<RegistroGestionDto?> CreateRegistroAsync(Guid gestionId, CreateRegistroGestionRequest request);
    }
}