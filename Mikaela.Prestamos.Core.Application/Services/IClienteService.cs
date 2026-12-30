using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IClienteService
    {
        Task<List<ClienteDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ClienteListPagedDto> GetAllPagedAsync(ClienteFiltrosDto filtros, CancellationToken cancellationToken = default);
        Task<ClienteDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ClienteDto?> FindByDocumentoAsync(Guid tipoDocumentoId, string numeroDocumento, CancellationToken cancellationToken = default);
        Task<ClienteDto> CreateAsync(CreateClienteRequest request, CancellationToken cancellationToken = default);
        Task<ClienteDto?> UpdateAsync(Guid id, UpdateClienteRequest request, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ClienteDto?> AssignGestorAsync(Guid id, string gestorId, CancellationToken cancellationToken = default);
    }
}
