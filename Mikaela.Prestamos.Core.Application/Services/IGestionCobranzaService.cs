using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IGestionCobranzaService
    {
        Task<List<GestionCobranzaDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<GestionCobranzaDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<GestionCobranzaDto>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default);
        Task<List<GestionCobranzaDto>> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default);
        Task<GestionCobranzaDto> CreateAsync(CreateGestionCobranzaRequest request, CancellationToken cancellationToken = default);
        Task<GestionCobranzaDto?> AsignarGestorAsync(Guid id, AsignarGestorRequest request, CancellationToken cancellationToken = default);
        Task<List<RegistroGestionDto>> GetRegistrosAsync(Guid gestionId, CancellationToken cancellationToken = default);
    }
}
