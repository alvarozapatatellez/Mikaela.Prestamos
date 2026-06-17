using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IContratoService
    {
        Task<ContratoDto?> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default);
        Task<FirmaDigitalDto> AddFirmaAsync(Guid contratoId, AddFirmaRequest request, CancellationToken cancellationToken = default);
    }
}
