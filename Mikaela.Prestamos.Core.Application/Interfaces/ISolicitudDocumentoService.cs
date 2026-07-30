using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface ISolicitudDocumentoService
    {
        Task<List<SolicitudDocumentoDto>> GetBySolicitudAsync(Guid solicitudCreditoId, CancellationToken cancellationToken = default);
        Task<SolicitudDocumentoDto> SubirAsync(Guid solicitudCreditoId, SubirSolicitudDocumentoRequest request, CancellationToken cancellationToken = default);
        Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
