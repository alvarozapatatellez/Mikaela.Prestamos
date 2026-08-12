using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;
namespace Mikaela.Prestamos.Core.Application.Services
{
    public class VisitaPagoService : IVisitaPagoService
    {
        private readonly IRutaVisitaRepository _rutaRepo;
        private readonly IPagoService _pagoService;
        private readonly IUnitOfWork _unitOfWork;

        public VisitaPagoService(
            IRutaVisitaRepository rutaRepo,
            IPagoService pagoService,
            IUnitOfWork unitOfWork)
        {
            _rutaRepo = rutaRepo;
            _pagoService = pagoService;
            _unitOfWork = unitOfWork;
        }

        public async Task<PagoResultDto> RegistrarPagoVisitaAsync(Guid agendaId, CreatePagoRequest request, string usuario, CancellationToken cancellationToken = default)
        {
            var ruta = await _rutaRepo.GetByAgendaIdAsync(agendaId, cancellationToken)
                ?? throw new InvalidOperationException("Visita no encontrada en ninguna ruta");

            var agenda = ruta.Visitas.First(v => v.Id == agendaId);

            if (agenda.EstadoAgenda.Nombre != "EnCurso")
                throw new InvalidOperationException("Solo se puede registrar pagos en visitas que estén en curso");

            var prestamoId = agenda.GestionCobranza?.PrestamoId ?? agenda.GestionCliente?.PrestamoId;
            if (prestamoId is null)
                throw new InvalidOperationException("La visita no tiene un préstamo asociado");
            if (prestamoId.Value != request.PrestamoId)
                throw new InvalidOperationException("El préstamo del pago no corresponde al préstamo de la visita");

            request.AgendaGestionId = agendaId;

            var resultado = await _pagoService.RegistrarPagoAsync(request, usuario, cancellationToken);

            agenda.PagoId = resultado.Pago?.Id;
            agenda.UpdatedAt = DateTime.UtcNow;
            _rutaRepo.Update(ruta);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return resultado;
        }

        public async Task<ReciboPagoResultDto> GenerarReciboDeVisitaAsync(Guid agendaId, Guid pagoId, CancellationToken cancellationToken = default)
        {
            var ruta = await _rutaRepo.GetByAgendaIdAsync(agendaId, cancellationToken)
                ?? throw new InvalidOperationException("Visita no encontrada en ninguna ruta");

            var agenda = ruta.Visitas.First(v => v.Id == agendaId);

            var prestamoId = agenda.GestionCobranza?.PrestamoId ?? agenda.GestionCliente?.PrestamoId;
            if (prestamoId is null)
                throw new InvalidOperationException("La visita no tiene un préstamo asociado");

            var pago = await _pagoService.GetByIdAsync(pagoId, cancellationToken);
            if (pago is null)
                throw new InvalidOperationException("Pago no encontrado");
            if (pago.PrestamoId != prestamoId.Value)
                throw new InvalidOperationException("El pago no corresponde a esta visita");

            return await _pagoService.GenerarReciboHtmlAsync(pagoId, cancellationToken);
        }
    }
}
