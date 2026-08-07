using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IGestionClienteService
    {
        Task<List<GestionClienteDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<GestionClienteDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<GestionClienteDto>> GetByClienteAsync(Guid clienteId, CancellationToken cancellationToken = default);
        Task<List<GestionClienteDto>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default);
        Task<List<GestionClienteDto>> GetPendientesAsync(CancellationToken cancellationToken = default);
        Task<GestionClienteDto> CreateAsync(CreateGestionClienteRequest request, CancellationToken cancellationToken = default);
        Task<GestionClienteDto?> UpdateAsync(Guid id, UpdateGestionClienteRequest request, CancellationToken cancellationToken = default);
    }
}
