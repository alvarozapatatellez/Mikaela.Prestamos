using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IRegistroGestionService
    {
        Task<RegistroGestionDto> CreateAsync(CreateRegistroGestionRequest request, CancellationToken cancellationToken = default);
        Task<List<RegistroGestionDto>> GetByGestionCobranzaAsync(Guid gestionCobranzaId, CancellationToken cancellationToken = default);
        Task<List<RegistroGestionDto>> GetByGestorAsync(string gestorId, DateTime desde, DateTime hasta, CancellationToken cancellationToken = default);
    }
}
