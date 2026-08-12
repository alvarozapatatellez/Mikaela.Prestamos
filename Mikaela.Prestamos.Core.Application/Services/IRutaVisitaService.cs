using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IRutaVisitaService
    {
        Task<List<RutaVisitaDto>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default);
        Task<List<RutaVisitaDto>> GetByFechaAsync(DateOnly fecha, CancellationToken cancellationToken = default);
        Task<RutaVisitaDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<RutaVisitaDto> CreateAsync(CreateRutaVisitaRequest request, string userId, CancellationToken cancellationToken = default);
        Task<bool> IniciarRutaAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> CompletarRutaAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> CancelarRutaAsync(Guid id, CancellationToken cancellationToken = default);
        Task<AgendaGestionDto> IniciarVisitaAsync(Guid agendaId, IniciarVisitaRequest request, CancellationToken cancellationToken = default);
        Task<AgendaGestionDto> CompletarVisitaAsync(Guid agendaId, CompletarVisitaRequest request, CancellationToken cancellationToken = default);
        Task<AgendaGestionDto> RegistrarActividadAsync(Guid agendaId, RegistrarActividadVisitaRequest request, string userId, CancellationToken cancellationToken = default);
        Task<AgendaGestionDto> RegistrarGeorreferenciaAsync(Guid agendaId, GeorreferenciaVisitaRequest request, string userId, CancellationToken cancellationToken = default);
        Task<AgendaGestionDto> MaterializarDesembolsoAsync(Guid agendaId, DesembolsoVisitaRequest request, string userId, CancellationToken cancellationToken = default);
        Task<AgendaGestionDto> CrearSolicitudCreditoAsync(Guid agendaId, SolicitudCreditoVisitaRequest request, string userId, CancellationToken cancellationToken = default);
        Task<bool> ConfirmarVisitaAsync(Guid agendaId, CancellationToken cancellationToken = default);
        Task<PrestamoDetalleDto?> GetPrestamoDeVisitaAsync(Guid agendaId, CancellationToken cancellationToken = default);
    }
}
