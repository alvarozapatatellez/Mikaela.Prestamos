using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface IConsecutivoService
    {
        Task<string> GenerarSiguienteAsync(string codigo, CancellationToken cancellationToken = default);
        Task<string> GenerarSiguienteParaEntidadAsync(string entidad, CancellationToken cancellationToken = default);
        Task<IEnumerable<ConsecutivoDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ConsecutivoDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ConsecutivoDto> CreateAsync(CreateConsecutivoRequest request, CancellationToken cancellationToken = default);
        Task<ConsecutivoDto?> UpdateAsync(Guid id, UpdateConsecutivoRequest request, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
