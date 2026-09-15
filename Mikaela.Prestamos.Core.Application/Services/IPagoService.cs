using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IPagoService
    {
        Task<PagoResultDto> RegistrarPagoAsync(CreatePagoRequest request, string usuario, CancellationToken cancellationToken = default);
        Task<PagoResultDto?> CerrarPrestamoAnteriorAsync(Guid prestamoNuevoId, string usuario, CancellationToken cancellationToken = default);
        Task<AnularPagoResultDto> AnularPagoAsync(Guid id, AnularPagoRequest request, string usuario, CancellationToken cancellationToken = default);
        Task<ReciboPagoResultDto> GenerarReciboHtmlAsync(Guid pagoId, CancellationToken cancellationToken = default);
        Task<List<PagoDto>> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default);
        Task<PagoDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
