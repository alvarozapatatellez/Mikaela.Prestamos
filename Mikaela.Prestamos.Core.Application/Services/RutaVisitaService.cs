using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class RutaVisitaService : IRutaVisitaService
    {
        private readonly IRutaVisitaRepository _rutaRepo;
        private readonly IGestorCobranzaRepository _gestorRepo;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IUnitOfWork _unitOfWork;

        public RutaVisitaService(
            IRutaVisitaRepository rutaRepo,
            IGestorCobranzaRepository gestorRepo,
            ICatalogoLookup catalogoLookup,
            IUnitOfWork unitOfWork)
        {
            _rutaRepo = rutaRepo;
            _gestorRepo = gestorRepo;
            _catalogoLookup = catalogoLookup;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<RutaVisitaDto>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default)
        {
            var rutas = await _rutaRepo.GetByGestorAsync(gestorId, cancellationToken);
            return rutas.Select(MapToRutaDto).ToList();
        }

        public async Task<List<RutaVisitaDto>> GetByFechaAsync(DateOnly fecha, CancellationToken cancellationToken = default)
        {
            var rutas = await _rutaRepo.GetByFechaAsync(fecha, cancellationToken);
            return rutas.Select(MapToRutaDto).ToList();
        }

        public async Task<RutaVisitaDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var ruta = await _rutaRepo.GetWithVisitasAsync(id, cancellationToken);
            return ruta is null ? null : MapToRutaDto(ruta);
        }

        public async Task<RutaVisitaDto> CreateAsync(CreateRutaVisitaRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var gestor = await _gestorRepo.GetByAuthUserIdAsync(request.GestorId, cancellationToken);
            if (gestor is null)
                throw new InvalidOperationException("Gestor de cobranza no encontrado con ese AuthUserId");

            var estadoProgramada = await _catalogoLookup.GetByNameAsync<EstadoRuta>("Programada", cancellationToken);
            var estadoPendiente = await _catalogoLookup.GetByNameAsync<EstadoAgenda>("Pendiente", cancellationToken);

            using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var ruta = new RutaVisita
                {
                    GestorId = request.GestorId,
                    Nombre = request.Nombre ?? $"Ruta - {request.Fecha:yyyy-MM-dd}",
                    Fecha = request.Fecha,
                    EstadoRutaId = estadoProgramada.Id,
                    CreatedBy = userId,
                };

                await _rutaRepo.AddAsync(ruta, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                foreach (var visitaReq in request.Visitas)
                {
                    var agenda = new AgendaGestion
                    {
                        GestionCobranzaId = visitaReq.GestionCobranzaId,
                        RutaVisitaId = ruta.Id,
                        GestorId = request.GestorId,
                        FechaProgramada = visitaReq.FechaProgramada,
                        DireccionVisita = visitaReq.DireccionVisita,
                        TipoVisitaId = visitaReq.TipoVisitaId,
                        EstadoAgendaId = estadoPendiente.Id,
                        UbicacionInicio = visitaReq.Latitud.ToPoint(visitaReq.Longitud),
                        Notas = visitaReq.Notas,
                        CreatedBy = userId,
                    };
                    ruta.Visitas.Add(agenda);
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitAsync(transaction, cancellationToken);

                return MapToRutaDto(ruta);
            }
            catch
            {
                await _unitOfWork.RollbackAsync(transaction, cancellationToken);
                throw;
            }
        }

        public async Task<bool> IniciarRutaAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var ruta = await _rutaRepo.GetByIdAsync(id, cancellationToken);
            if (ruta is null) return false;

            if (ruta.EstadoRuta.Nombre != "Programada")
                throw new InvalidOperationException("Solo se puede iniciar rutas en estado Programada");

            var estadoEnCurso = await _catalogoLookup.GetByNameAsync<EstadoRuta>("EnCurso", cancellationToken);
            ruta.EstadoRutaId = estadoEnCurso.Id;
            ruta.UpdatedAt = DateTime.UtcNow;

            _rutaRepo.Update(ruta);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> CompletarRutaAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var ruta = await _rutaRepo.GetWithVisitasAsync(id, cancellationToken);
            if (ruta is null) return false;

            if (ruta.EstadoRuta.Nombre != "EnCurso")
                throw new InvalidOperationException("Solo se puede completar rutas en estado EnCurso");

            var estadoCompletada = await _catalogoLookup.GetByNameAsync<EstadoRuta>("Completada", cancellationToken);
            var estadoRealizada = await _catalogoLookup.GetByNameAsync<EstadoAgenda>("Realizada", cancellationToken);

            ruta.EstadoRutaId = estadoCompletada.Id;
            ruta.UpdatedAt = DateTime.UtcNow;

            foreach (var visita in ruta.Visitas.Where(v => v.EstadoAgenda.Nombre == "EnCurso"))
            {
                visita.EstadoAgendaId = estadoRealizada.Id;
                visita.FechaFin = DateTime.UtcNow;
                visita.UpdatedAt = DateTime.UtcNow;
            }

            _rutaRepo.Update(ruta);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> CancelarRutaAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var ruta = await _rutaRepo.GetByIdAsync(id, cancellationToken);
            if (ruta is null) return false;

            if (ruta.EstadoRuta.Nombre is "Completada" or "Cancelada")
                throw new InvalidOperationException("No se puede cancelar una ruta ya completada o cancelada");

            var estadoCancelada = await _catalogoLookup.GetByNameAsync<EstadoRuta>("Cancelada", cancellationToken);
            ruta.EstadoRutaId = estadoCancelada.Id;
            ruta.UpdatedAt = DateTime.UtcNow;

            _rutaRepo.Update(ruta);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<AgendaGestionDto> IniciarVisitaAsync(Guid agendaId, IniciarVisitaRequest request, CancellationToken cancellationToken = default)
        {
            var ruta = await FindRutaByAgendaIdAsync(agendaId, cancellationToken);
            var agenda = ruta.Visitas.First(v => v.Id == agendaId);

            if (agenda.EstadoAgenda.Nombre != "Pendiente")
                throw new InvalidOperationException("Solo se puede iniciar visitas en estado Pendiente");

            if (ruta.EstadoRuta.Nombre != "EnCurso")
                throw new InvalidOperationException("Debe iniciar la ruta antes de iniciar una visita");

            var estadoEnCurso = await _catalogoLookup.GetByNameAsync<EstadoAgenda>("EnCurso", cancellationToken);
            agenda.EstadoAgendaId = estadoEnCurso.Id;
            agenda.FechaInicio = DateTime.UtcNow;
            agenda.UbicacionInicio = request.Latitud.ToPoint(request.Longitud);
            agenda.UpdatedAt = DateTime.UtcNow;

            _rutaRepo.Update(ruta);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToAgendaDto(agenda);
        }

        public async Task<AgendaGestionDto> CompletarVisitaAsync(Guid agendaId, CompletarVisitaRequest request, CancellationToken cancellationToken = default)
        {
            var ruta = await FindRutaByAgendaIdAsync(agendaId, cancellationToken);
            var agenda = ruta.Visitas.First(v => v.Id == agendaId);

            if (agenda.EstadoAgenda.Nombre != "EnCurso")
                throw new InvalidOperationException("Solo se puede completar visitas que estén en curso");

            var estadoRealizada = await _catalogoLookup.GetByNameAsync<EstadoAgenda>("Realizada", cancellationToken);
            agenda.EstadoAgendaId = estadoRealizada.Id;
            agenda.FechaFin = DateTime.UtcNow;
            agenda.FechaRealizada = DateTime.UtcNow;
            agenda.UbicacionFin = request.LatitudFin.ToPoint(request.LongitudFin);
            agenda.Notas = request.Notas;
            agenda.UpdatedAt = DateTime.UtcNow;

            _rutaRepo.Update(ruta);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToAgendaDto(agenda);
        }

        public async Task<bool> ConfirmarVisitaAsync(Guid agendaId, CancellationToken cancellationToken = default)
        {
            var ruta = await FindRutaByAgendaIdAsync(agendaId, cancellationToken);
            var agenda = ruta.Visitas.First(v => v.Id == agendaId);

            agenda.Confirmada = true;
            agenda.UpdatedAt = DateTime.UtcNow;

            _rutaRepo.Update(ruta);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        private async Task<RutaVisita> FindRutaByAgendaIdAsync(Guid agendaId, CancellationToken cancellationToken)
        {
            var rutas = await _rutaRepo.GetAllAsync(cancellationToken);
            foreach (var ruta in rutas)
            {
                var full = await _rutaRepo.GetWithVisitasAsync(ruta.Id, cancellationToken);
                if (full!.Visitas.Any(v => v.Id == agendaId))
                    return full;
            }
            throw new InvalidOperationException("Visita no encontrada en ninguna ruta");
        }

        private static RutaVisitaDto MapToRutaDto(RutaVisita r)
        {
            return new RutaVisitaDto
            {
                Id = r.Id,
                GestorId = r.GestorId,
                GestorNombre = r.GestorId,
                Nombre = r.Nombre,
                Fecha = r.Fecha,
                EstadoRutaId = r.EstadoRutaId,
                EstadoRutaNombre = r.EstadoRuta?.Nombre ?? string.Empty,
                CreatedAt = r.CreatedAt,
                Visitas = r.Visitas?.Select(MapToAgendaDto).ToList() ?? [],
            };
        }

        private static AgendaGestionDto MapToAgendaDto(AgendaGestion a)
        {
            return new AgendaGestionDto
            {
                Id = a.Id,
                GestionCobranzaId = a.GestionCobranzaId,
                RutaVisitaId = a.RutaVisitaId,
                GestorId = a.GestorId,
                FechaProgramada = a.FechaProgramada,
                FechaRealizada = a.FechaRealizada,
                FechaInicio = a.FechaInicio,
                FechaFin = a.FechaFin,
                DireccionVisita = a.DireccionVisita,
                Confirmada = a.Confirmada,
                TipoVisitaId = a.TipoVisitaId,
                TipoVisitaNombre = a.TipoVisita?.Nombre ?? string.Empty,
                EstadoAgendaId = a.EstadoAgendaId,
                EstadoAgendaNombre = a.EstadoAgenda?.Nombre ?? string.Empty,
                Latitud = a.UbicacionInicio.GetLatitud(),
                Longitud = a.UbicacionInicio.GetLongitud(),
                LatitudFin = a.UbicacionFin.GetLatitud(),
                LongitudFin = a.UbicacionFin.GetLongitud(),
                Notas = a.Notas,
            };
        }
    }
}
