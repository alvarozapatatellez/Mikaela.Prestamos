using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IVisitaPagoService
    {
        Task<PagoResultDto> RegistrarPagoVisitaAsync(Guid agendaId, CreatePagoRequest request, string usuario, CancellationToken cancellationToken = default);
    }
}
