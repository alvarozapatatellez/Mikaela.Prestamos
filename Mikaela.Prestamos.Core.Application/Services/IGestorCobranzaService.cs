using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IGestorCobranzaService
    {
        Task<List<GestorCobranzaDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<GestorCobranzaDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<GestorCobranzaDto> CreateAsync(CreateGestorCobranzaRequest request, CancellationToken cancellationToken = default);
        Task<GestorCobranzaDto?> UpdateAsync(Guid id, UpdateGestorCobranzaRequest request, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
