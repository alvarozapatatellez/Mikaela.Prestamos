using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface IReglaNegocioService
    {
        Task<T> ObtenerValorAsync<T>(Guid? clasificacionId, string categoria, string clave, T valorDefault, CancellationToken cancellationToken = default);
        Task<IEnumerable<ReglaNegocioClasificacionDto>> GetByCategoriaAsync(string categoria, CancellationToken cancellationToken = default);
        Task<ReglaNegocioClasificacionDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ReglaNegocioClasificacionDto> CreateAsync(CreateReglaNegocioClasificacionRequest request, CancellationToken cancellationToken = default);
        Task<ReglaNegocioClasificacionDto?> UpdateAsync(Guid id, UpdateReglaNegocioClasificacionRequest request, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
