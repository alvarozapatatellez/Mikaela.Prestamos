using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IGestionClienteRepository : IBaseRepository<GestionCliente>
    {
        Task<GestionCliente?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<GestionCliente>> GetByClienteAsync(Guid clienteId, CancellationToken cancellationToken = default);
        Task<List<GestionCliente>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default);
        Task<List<GestionCliente>> GetPendientesAsync(CancellationToken cancellationToken = default);
    }
}
