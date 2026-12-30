using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Domain.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class RutaVisitaService : IRutaVisitaService
    {
        private readonly IRutaVisitaRepository _rutaRepo;
        private readonly IGestorCobranzaRepository _gestorRepo;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;
        private readonly IGeocercaService _geocercaService;
        private readonly IRegistroGestionRepository _registroRepo;
        private readonly IVisitaEventoPublisher _eventoPublisher;
        private readonly IGestionCobranzaRepository _gestionRepo;
        private readonly ISolicitudCreditoService _solicitudCreditoService;
        private readonly IPrestamoService _prestamoService;
        private readonly INotificacionService _notificacionService;
        private readonly IPagoService _pagoService;
        private readonly IFileStorageService _fileStorage;

        public RutaVisitaService(
            IRutaVisitaRepository rutaRepo,
            IGestorCobranzaRepository gestorRepo,
            ICatalogoLookup catalogoLookup,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo,
            IGeocercaService geocercaService,
            IRegistroGestionRepository registroRepo,
            IVisitaEventoPublisher eventoPublisher,
            IGestionCobranzaRepository gestionRepo,
            ISolicitudCreditoService solicitudCreditoService,
            IPrestamoService prestamoService,
            INotificacionService notificacionService,
            IPagoService pagoService,
            IFileStorageService fileStorage)
        {
            _rutaRepo = rutaRepo;
            _gestorRepo = gestorRepo;
            _catalogoLookup = catalogoLookup;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
            _geocercaService = geocercaService;
            _registroRepo = registroRepo;
            _eventoPublisher = eventoPublisher;
            _gestionRepo = gestionRepo;
            _solicitudCreditoService = solicitudCreditoService;
            _prestamoService = prestamoService;
            _notificacionService = notificacionService;
            _pagoService = pagoService;
            _fileStorage = fileStorage;
        }

        public async Task<List<RutaVisitaDto>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default)
        {
            if (!_currentUser.Permissions.Contains("Rutas.ReadAll"))
            {
                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                if (gestorId != _currentUser.UserId && !ids.Contains(gestorId))
                    return [];
            }

            var rutas = await _rutaRepo.GetByGestorAsync(gestorId, cancellationToken);
            return await MapToRutaDtosAsync(rutas, cancellationToken);
        }

        public async Task<List<RutaVisitaDto>> GetByFechaAsync(DateOnly fecha, CancellationToken cancellationToken = default)
        {
            List<RutaVisita> rutas;
            if (_currentUser.Permissions.Contains("Rutas.ReadAll"))
            {
                rutas = await _rutaRepo.GetByFechaAsync(fecha, cancellationToken);
            }
            else
            {
                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                rutas = await _rutaRepo.GetAllAsync(r =>
                    r.Fecha == fecha &&
                    (r.GestorId == _currentUser.UserId || (r.GestorId != null && ids.Contains(r.GestorId))), cancellationToken);
            }

            return await MapToRutaDtosAsync(rutas, cancellationToken);
        }

        public async Task<RutaVisitaDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var ruta = await _rutaRepo.GetWithVisitasAsync(id, true, cancellationToken);
            if (ruta is null) return null;

            var names = await GetGestorNamesAsync([ruta], cancellationToken);
            var fechasVencimiento = await GetFechasVencimientoAsync([ruta], cancellationToken);
            return MapToRutaDto(ruta, names, incluirPrestamo: true, fechasVencimiento: fechasVencimiento);
        }

        private async Task<Dictionary<string, string>> GetGestorNamesAsync(IEnumerable<RutaVisita> rutas, CancellationToken cancellationToken)
        {
            var authIds = rutas.Select(r => r.GestorId).Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var id in authIds)
            {
                var gestor = await _gestorRepo.GetByAuthUserIdAsync(id, cancellationToken);
                names[id] = gestor?.NombreCompleto ?? id;
            }

            return names;
        }

        private async Task<List<RutaVisitaDto>> MapToRutaDtosAsync(List<RutaVisita> rutas, CancellationToken cancellationToken)
        {
            var names = await GetGestorNamesAsync(rutas, cancellationToken);
            var fechasVencimiento = await GetFechasVencimientoAsync(rutas, cancellationToken);
            return rutas.Select(r => MapToRutaDto(r, names, fechasVencimiento: fechasVencimiento)).ToList();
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
                    TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                    GestorId = request.GestorId,
                    Nombre = request.Nombre ?? $"Ruta - {request.Fecha:yyyy-MM-dd}",
                    Fecha = request.Fecha,
                    EstadoRutaId = estadoProgramada.Id,
                    CreatedBy = userId,
                };

                await _rutaRepo.AddAsync(ruta, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var agendas = new List<AgendaGestion>();
                foreach (var visitaReq in request.Visitas)
                {
                    var agenda = new AgendaGestion
                    {
                        TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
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
                    agendas.Add(agenda);
                }

                await _unitOfWork.AddRangeAsync(agendas, cancellationToken);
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
            var ruta = await _rutaRepo.GetWithVisitasAsync(id, false, cancellationToken);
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
            var ruta = await _rutaRepo.GetWithVisitasAsync(id, false, cancellationToken);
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
            var ruta = await _rutaRepo.GetWithVisitasAsync(id, false, cancellationToken);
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

            var cliente = agenda.GestionCobranza?.Prestamo?.Cliente ?? agenda.GestionCliente?.Cliente;
            var geocerca = await _geocercaService.ValidarAsync(
                _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                cliente?.Ubicacion,
                request.Latitud,
                request.Longitud,
                cliente?.RadioGeocercaMts,
                cancellationToken);
            agenda.DentroGeocerca = geocerca.DentroGeocerca;
            agenda.DistanciaGeocercaMts = geocerca.DistanciaMetros;
            agenda.UpdatedAt = DateTime.UtcNow;

            _rutaRepo.Update(ruta);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await PublishVisitaIniciadaAsync(ruta, agenda, cancellationToken);

            return MapToAgendaDto(agenda, fechasVencimiento: await GetFechasVencimientoAsync(agenda, cancellationToken));
        }

        public async Task<AgendaGestionDto> CompletarVisitaAsync(Guid agendaId, CompletarVisitaRequest request, CancellationToken cancellationToken = default)
        {
            var ruta = await FindRutaByAgendaIdAsync(agendaId, cancellationToken);
            var agenda = ruta.Visitas.First(v => v.Id == agendaId);

            if (agenda.EstadoAgenda.Nombre != "EnCurso")
                throw new InvalidOperationException("Solo se puede completar visitas que estén en curso");

            if (string.IsNullOrWhiteSpace(request.Resultado))
                throw new InvalidOperationException("Debe indicar el resultado de la visita");

            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var resultadosValidos = await _geocercaService.ObtenerResultadosVisitaAsync(tenantId, cancellationToken);
            if (resultadosValidos.Count > 0 && !resultadosValidos.Contains(request.Resultado))
                throw new InvalidOperationException($"Resultado no válido. Opciones: {string.Join(", ", resultadosValidos)}");

            var estadoRealizada = await _catalogoLookup.GetByNameAsync<EstadoAgenda>("Realizada", cancellationToken);
            var tipoGestionVisita = await _catalogoLookup.GetByNameAsync<TipoGestion>("Visita", cancellationToken);
            var estadoGestionClienteAtendida = await _catalogoLookup.GetByNameAsync<EstadoGestionCliente>("Atendida", cancellationToken);

            var fechaFin = DateTime.UtcNow;
            var duracionMinutos = agenda.FechaInicio.HasValue
                ? Math.Round((fechaFin - agenda.FechaInicio.Value).TotalMinutes, 1)
                : 0;

            using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                agenda.EstadoAgendaId = estadoRealizada.Id;
                agenda.FechaFin = fechaFin;
                agenda.FechaRealizada = fechaFin;
                agenda.UbicacionFin = request.LatitudFin.ToPoint(request.LongitudFin);
                agenda.Notas = request.Notas;
                agenda.Resultado = request.Resultado;
                agenda.PersonaContacto = request.PersonaContacto;
                agenda.UpdatedAt = fechaFin;

                var registro = new RegistroGestion
                {
                    TenantId = tenantId,
                    GestionCobranzaId = agenda.GestionCobranzaId,
                    GestionClienteId = agenda.GestionClienteId,
                    AgendaGestionId = agenda.Id,
                    TipoGestionId = tipoGestionVisita.Id,
                    FechaGestion = fechaFin,
                    Resultado = request.Resultado,
                    Notas = request.Notas,
                    PersonaContacto = request.PersonaContacto,
                    FirmaBase64 = string.Empty,
                    EvidenciaFotografica = string.Empty,
                    Ubicacion = request.LatitudFin.ToPoint(request.LongitudFin),
                    PagoId = agenda.PagoId,
                    CreatedBy = _currentUser.UserId,
                };

                // Subir firma y evidencia a Garage (una sola vez, se comparte entre agenda y registro).
                // Si el request no trae firma/foto nueva pero la visita ya tiene registros con ellas,
                // se conserva la última evidencia registrada (así el diálogo "Ver visita" la muestra).
                var ultimoConFirma = agenda.Registros?
                    .Where(r => !string.IsNullOrWhiteSpace(r.FirmaUrl) || !string.IsNullOrWhiteSpace(r.FirmaBase64))
                    .OrderByDescending(r => r.FechaGestion)
                    .FirstOrDefault();

                var ultimoConEvidencia = agenda.Registros?
                    .Where(r => !string.IsNullOrWhiteSpace(r.EvidenciaUrl) || !string.IsNullOrWhiteSpace(r.EvidenciaFotografica))
                    .OrderByDescending(r => r.FechaGestion)
                    .FirstOrDefault();

                if (!string.IsNullOrWhiteSpace(request.FirmaBase64))
                {
                    var firmaResult = await _fileStorage.UploadAsync(
                        "registros_gestion",
                        registro.Id.ToString(),
                        "firma.png",
                        request.FirmaBase64,
                        "image/png",
                        cancellationToken);
                    registro.FirmaObjectKey = firmaResult.ObjectKey;
                    registro.FirmaUrl = firmaResult.PublicUrl;
                }
                else if (ultimoConFirma is not null)
                {
                    registro.FirmaObjectKey = ultimoConFirma.FirmaObjectKey;
                    registro.FirmaUrl = ultimoConFirma.FirmaUrl;
                }

                if (!string.IsNullOrWhiteSpace(request.EvidenciaFotografica))
                {
                    var evidenciaResult = await _fileStorage.UploadAsync(
                        "registros_gestion",
                        registro.Id.ToString(),
                        "evidencia.jpg",
                        request.EvidenciaFotografica,
                        "image/jpeg",
                        cancellationToken);
                    registro.EvidenciaObjectKey = evidenciaResult.ObjectKey;
                    registro.EvidenciaUrl = evidenciaResult.PublicUrl;
                }
                else if (ultimoConEvidencia is not null)
                {
                    registro.EvidenciaObjectKey = ultimoConEvidencia.EvidenciaObjectKey;
                    registro.EvidenciaUrl = ultimoConEvidencia.EvidenciaUrl;
                }

                agenda.FirmaObjectKey = registro.FirmaObjectKey;
                agenda.FirmaUrl = registro.FirmaUrl;
                agenda.EvidenciaObjectKey = registro.EvidenciaObjectKey;
                agenda.EvidenciaUrl = registro.EvidenciaUrl;
                agenda.FirmaBase64 = null;
                agenda.EvidenciaFotografica = null;

                await _registroRepo.AddAsync(registro, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                agenda.RegistroGestionId = registro.Id;

                if (agenda.GestionClienteId.HasValue && agenda.GestionCliente is not null)
                {
                    agenda.GestionCliente.EstadoId = estadoGestionClienteAtendida.Id;
                    agenda.GestionCliente.FechaEjecucion = fechaFin;
                    agenda.GestionCliente.UpdatedAt = fechaFin;
                }

                _rutaRepo.Update(ruta);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                await _unitOfWork.CommitAsync(transaction, cancellationToken);

                await PublishVisitaFinalizadaAsync(ruta, agenda, cancellationToken);

                return MapToAgendaDto(agenda, fechasVencimiento: await GetFechasVencimientoAsync(agenda, cancellationToken));
            }
            catch
            {
                await _unitOfWork.RollbackAsync(transaction, cancellationToken);
                throw;
            }
        }

        public async Task<AgendaGestionDto> RegistrarActividadAsync(Guid agendaId, RegistrarActividadVisitaRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var ruta = await FindRutaByAgendaIdAsync(agendaId, cancellationToken);
            var agenda = ruta.Visitas.First(v => v.Id == agendaId);
            ValidarVisitaEnCurso(agenda);

            var tipoGestion = await _catalogoLookup.GetByIdAsync<TipoGestion>(request.TipoGestionId, cancellationToken)
                ?? throw new InvalidOperationException("Tipo de gestión no encontrado");

            if (tipoGestion.TipoAccion != TipoAccionGestion.Ninguna)
                throw new InvalidOperationException($"La actividad '{tipoGestion.Nombre}' tiene una acción asociada y debe registrarse desde su propio botón.");

            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var fecha = DateTime.UtcNow;

            var registro = new RegistroGestion
            {
                TenantId = tenantId,
                GestionCobranzaId = agenda.GestionCobranzaId,
                GestionClienteId = agenda.GestionClienteId,
                AgendaGestionId = agenda.Id,
                TipoGestionId = tipoGestion.Id,
                FechaGestion = fecha,
                FechaInicio = request.FechaInicio,
                Resultado = request.Resultado,
                Notas = request.Notas,
                PersonaContacto = request.PersonaContacto,
                FirmaBase64 = string.Empty,
                EvidenciaFotografica = string.Empty,
                Ubicacion = request.Latitud.ToPoint(request.Longitud),
                PagoId = agenda.PagoId,
                CreatedBy = userId,
            };

            if (!string.IsNullOrWhiteSpace(request.FirmaBase64))
            {
                var firmaResult = await _fileStorage.UploadAsync(
                    "registros_gestion",
                    registro.Id.ToString(),
                    "firma.png",
                    request.FirmaBase64,
                    "image/png",
                    cancellationToken);
                registro.FirmaObjectKey = firmaResult.ObjectKey;
                registro.FirmaUrl = firmaResult.PublicUrl;
            }

            if (!string.IsNullOrWhiteSpace(request.EvidenciaFotografica))
            {
                var evidenciaResult = await _fileStorage.UploadAsync(
                    "registros_gestion",
                    registro.Id.ToString(),
                    "evidencia.jpg",
                    request.EvidenciaFotografica,
                    "image/jpeg",
                    cancellationToken);
                registro.EvidenciaObjectKey = evidenciaResult.ObjectKey;
                registro.EvidenciaUrl = evidenciaResult.PublicUrl;
            }

            await _registroRepo.AddAsync(registro, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToAgendaDto(agenda, fechasVencimiento: await GetFechasVencimientoAsync(agenda, cancellationToken));
        }

        public async Task<AgendaGestionDto> RegistrarGeorreferenciaAsync(Guid agendaId, GeorreferenciaVisitaRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var ruta = await FindRutaByAgendaIdAsync(agendaId, cancellationToken);
            var agenda = ruta.Visitas.First(v => v.Id == agendaId);
            ValidarVisitaEnCurso(agenda);

            var tipoGeorreferencia = await _catalogoLookup.GetByNameAsync<TipoGestion>("Georreferencia", cancellationToken);

            var cliente = agenda.GestionCobranza?.Prestamo?.Cliente ?? agenda.GestionCliente?.Cliente;
            if (cliente is null)
                throw new InvalidOperationException("La visita no tiene un cliente asociado para actualizar su ubicación");

            if (request.Latitud.HasValue && request.Longitud.HasValue)
                cliente.Ubicacion = request.Latitud.ToPoint(request.Longitud);

            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var fecha = DateTime.UtcNow;

            var registro = new RegistroGestion
            {
                TenantId = tenantId,
                GestionCobranzaId = agenda.GestionCobranzaId,
                GestionClienteId = agenda.GestionClienteId,
                AgendaGestionId = agenda.Id,
                TipoGestionId = tipoGeorreferencia.Id,
                FechaGestion = fecha,
                FechaInicio = request.FechaInicio,
                Resultado = "Actualizada",
                Notas = request.Notas,
                Ubicacion = request.Latitud.ToPoint(request.Longitud),
                PagoId = agenda.PagoId,
                CreatedBy = userId,
            };

            await _registroRepo.AddAsync(registro, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToAgendaDto(agenda, fechasVencimiento: await GetFechasVencimientoAsync(agenda, cancellationToken));
        }

        public async Task<AgendaGestionDto> MaterializarDesembolsoAsync(Guid agendaId, DesembolsoVisitaRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var ruta = await FindRutaByAgendaIdAsync(agendaId, cancellationToken);
            var agenda = ruta.Visitas.First(v => v.Id == agendaId);
            ValidarVisitaEnCurso(agenda);

            GestionCobranza gestion;
            if (agenda.GestionCobranzaId.HasValue)
            {
                gestion = await _gestionRepo.GetWithDetailsAsync(agenda.GestionCobranzaId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Gestión de cobranza no encontrada");
            }
            else
            {
                gestion = agenda.GestionCliente?.Prestamo?.GestionCobranza
                    ?? throw new InvalidOperationException("La visita no tiene gestión de cobranza asociada");
            }

            if (gestion.Estado?.Nombre != "PendienteDesembolso")
                throw new InvalidOperationException("El préstamo no está pendiente de desembolso");

            var registrosPrevios = await _registroRepo.GetByGestionCobranzaAsync(gestion.Id, cancellationToken);
            if (registrosPrevios.Any(r => r.TipoGestion?.Nombre == "Desembolso" && r.Resultado != "Pendiente"))
                throw new InvalidOperationException("El desembolso ya fue entregado");

            var tipoDesembolso = await _catalogoLookup.GetByNameAsync<TipoGestion>("Desembolso", cancellationToken);
            var estadoAlDia = await _catalogoLookup.GetByNameAsync<EstadoGestionCobranza>("AlDía", cancellationToken);
            var estadoGestionClienteAtendida = await _catalogoLookup.GetByNameAsync<EstadoGestionCliente>("Atendida", cancellationToken);

            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var fecha = DateTime.UtcNow;

            var registro = new RegistroGestion
            {
                TenantId = tenantId,
                GestionCobranzaId = gestion.Id,
                GestionClienteId = agenda.GestionClienteId,
                AgendaGestionId = agenda.Id,
                TipoGestionId = tipoDesembolso.Id,
                FechaGestion = fecha,
                FechaInicio = request.FechaInicio,
                Resultado = string.IsNullOrWhiteSpace(request.Resultado) ? "Entregado" : request.Resultado,
                Notas = request.Notas,
                PersonaContacto = request.PersonaContacto,
                FirmaBase64 = string.Empty,
                EvidenciaFotografica = string.Empty,
                Ubicacion = request.Latitud.ToPoint(request.Longitud),
                PagoId = agenda.PagoId,
                CreatedBy = userId,
            };

            if (!string.IsNullOrWhiteSpace(request.FirmaBase64))
            {
                var firmaResult = await _fileStorage.UploadAsync(
                    "registros_gestion",
                    registro.Id.ToString(),
                    "firma.png",
                    request.FirmaBase64,
                    "image/png",
                    cancellationToken);
                registro.FirmaObjectKey = firmaResult.ObjectKey;
                registro.FirmaUrl = firmaResult.PublicUrl;
            }

            if (!string.IsNullOrWhiteSpace(request.EvidenciaFotografica))
            {
                var evidenciaResult = await _fileStorage.UploadAsync(
                    "registros_gestion",
                    registro.Id.ToString(),
                    "evidencia.jpg",
                    request.EvidenciaFotografica,
                    "image/jpeg",
                    cancellationToken);
                registro.EvidenciaObjectKey = evidenciaResult.ObjectKey;
                registro.EvidenciaUrl = evidenciaResult.PublicUrl;
            }

            await _registroRepo.AddAsync(registro, cancellationToken);

            gestion.EstadoId = estadoAlDia.Id;
            gestion.UpdatedAt = fecha;
            gestion.UpdatedBy = userId;

            if (agenda.GestionClienteId.HasValue && agenda.GestionCliente is not null)
            {
                agenda.GestionCliente.EstadoId = estadoGestionClienteAtendida.Id;
                agenda.GestionCliente.FechaEjecucion = fecha;
                agenda.GestionCliente.UpdatedAt = fecha;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (gestion.Prestamo is not null)
            {
                await _pagoService.CerrarPrestamoAnteriorAsync(gestion.Prestamo.Id, userId, cancellationToken);
            }

            if (!string.IsNullOrEmpty(gestion.GestorId))
            {
                await _notificacionService.CrearAsync(
                    tenantId,
                    gestion.GestorId,
                    "PrestamoDesembolsado",
                    $"Préstamo desembolsado - {gestion.Prestamo?.Codigo}",
                    $"El préstamo {gestion.Prestamo?.Codigo} fue desembolsado exitosamente.",
                    gestion.PrestamoId.ToString(),
                    cancellationToken);
            }

            return MapToAgendaDto(agenda, fechasVencimiento: await GetFechasVencimientoAsync(agenda, cancellationToken));
        }

        public async Task<AgendaGestionDto> CrearSolicitudCreditoAsync(Guid agendaId, SolicitudCreditoVisitaRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var ruta = await FindRutaByAgendaIdAsync(agendaId, cancellationToken);
            var agenda = ruta.Visitas.First(v => v.Id == agendaId);
            ValidarVisitaEnCurso(agenda);

            GestionCobranza gestion;
            if (agenda.GestionCobranzaId.HasValue)
            {
                gestion = await _gestionRepo.GetWithDetailsAsync(agenda.GestionCobranzaId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Gestión de cobranza no encontrada");
            }
            else
            {
                gestion = agenda.GestionCliente?.Prestamo?.GestionCobranza
                    ?? throw new InvalidOperationException("La visita no tiene gestión de cobranza asociada");
            }

            var prestamo = gestion.Prestamo;
            var cliente = prestamo?.Cliente;
            if (cliente is null)
                throw new InvalidOperationException("No se puede crear la solicitud: la visita no tiene cliente asociado");

            if (request.MontoSolicitado <= 0)
                throw new InvalidOperationException("Debe indicar el monto solicitado");
            if (request.Plazo <= 0)
                throw new InvalidOperationException("Debe indicar el plazo de la solicitud");
            if (prestamo is null)
                throw new InvalidOperationException("No se puede crear la solicitud: la visita no tiene préstamo asociado");
            if (!prestamo.TipoCuotaId.HasValue)
                throw new InvalidOperationException("No se puede crear la solicitud: el préstamo no tiene tipo de cuota asociado");

            var tipoSolicitud = await _catalogoLookup.GetByNameAsync<TipoGestion>("Solicitud de Crédito", cancellationToken);

            var solicitud = await _solicitudCreditoService.CreateAsync(new CreateSolicitudCreditoRequest
            {
                TipoOperacion = string.IsNullOrWhiteSpace(request.TipoOperacion) ? SolicitudCreditoTipoOperacion.Nuevo : request.TipoOperacion,
                ClienteId = cliente.Id,
                PrestamoId = prestamo.Id,
                NombreSolicitante = cliente.NombreCompleto,
                TipoDocumentoId = cliente.TipoDocumentoId,
                NumeroDocumento = cliente.NumeroDocumento,
                Direccion = cliente.Direccion,
                Telefono = cliente.Telefono,
                Email = cliente.Email,
                MontoSolicitado = request.MontoSolicitado,
                Plazo = request.Plazo,
                TasaInteres = request.TasaInteres,
                TipoCuotaId = prestamo.TipoCuotaId.Value,
                MonedaId = prestamo.MonedaId,
                TipoPrestamoId = prestamo.TipoPrestamoId,
                GestorId = userId,
                FirmaBase64 = request.FirmaBase64,
            }, userId, cancellationToken);

            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var fecha = DateTime.UtcNow;

            var registro = new RegistroGestion
            {
                TenantId = tenantId,
                GestionCobranzaId = gestion.Id,
                GestionClienteId = agenda.GestionClienteId,
                AgendaGestionId = agenda.Id,
                TipoGestionId = tipoSolicitud.Id,
                FechaGestion = fecha,
                FechaInicio = request.FechaInicio,
                Resultado = "Borrador",
                Notas = string.IsNullOrWhiteSpace(request.Notas)
                    ? $"Solicitud {solicitud.CodigoSolicitud} creada por monto {request.MontoSolicitado:N2}"
                    : request.Notas,
                PersonaContacto = request.PersonaContacto,
                FirmaBase64 = string.Empty,
                FirmaObjectKey = solicitud.FirmaObjectKey,
                FirmaUrl = solicitud.FirmaUrl,
                Ubicacion = request.Latitud.ToPoint(request.Longitud),
                PagoId = agenda.PagoId,
                CreatedBy = userId,
            };

            await _registroRepo.AddAsync(registro, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToAgendaDto(agenda, fechasVencimiento: await GetFechasVencimientoAsync(agenda, cancellationToken));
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

        public async Task<PrestamoDetalleDto?> GetPrestamoDeVisitaAsync(Guid agendaId, CancellationToken cancellationToken = default)
        {
            var ruta = await _rutaRepo.GetByAgendaIdAsync(agendaId, cancellationToken)
                ?? throw new InvalidOperationException("Visita no encontrada en ninguna ruta");

            if (!_currentUser.Permissions.Contains("Rutas.ReadAll"))
            {
                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                if (ruta.GestorId != _currentUser.UserId && !ids.Contains(ruta.GestorId))
                    throw new InvalidOperationException("No tiene permiso para ver el préstamo de esta visita.");
            }

            var agenda = ruta.Visitas.First(v => v.Id == agendaId);
            var prestamoId = agenda.GestionCobranza?.PrestamoId ?? agenda.GestionCliente?.PrestamoId;
            if (prestamoId is null)
                throw new InvalidOperationException("La visita no tiene un préstamo asociado");

            return await _prestamoService.GetDetalleResumenAsync(prestamoId.Value, cancellationToken);
        }

        private async Task PublishVisitaIniciadaAsync(RutaVisita ruta, AgendaGestion agenda, CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var gestorNombre = await ObtenerGestorNombreAsync(ruta.GestorId, cancellationToken);
            var clienteNombre = agenda.GestionCobranza?.Prestamo?.Cliente?.NombreCompleto
                ?? agenda.GestionCliente?.Cliente?.NombreCompleto
                ?? string.Empty;

            var visita = new VisitaActivaDto
            {
                VisitaId = agenda.Id,
                RutaId = ruta.Id,
                NombreRuta = ruta.Nombre ?? string.Empty,
                GestorId = ruta.GestorId,
                GestorNombre = gestorNombre,
                ClienteId = agenda.GestionCobranza?.Prestamo?.ClienteId ?? agenda.GestionCliente?.ClienteId,
                ClienteNombre = clienteNombre,
                PrestamoCodigo = agenda.GestionCobranza?.Prestamo?.Codigo ?? agenda.GestionCliente?.Prestamo?.Codigo,
                Direccion = agenda.GestionCobranza?.Prestamo?.Cliente?.Direccion
                    ?? agenda.GestionCliente?.Cliente?.Direccion
                    ?? agenda.DireccionVisita,
                Telefono = agenda.GestionCobranza?.Prestamo?.Cliente?.Telefono ?? agenda.GestionCliente?.Cliente?.Telefono,
                Latitud = agenda.UbicacionInicio.GetLatitud(),
                Longitud = agenda.UbicacionInicio.GetLongitud(),
                FechaProgramada = agenda.FechaProgramada,
                FechaInicio = agenda.FechaInicio,
                DentroGeocerca = agenda.DentroGeocerca,
                DistanciaGeocercaMts = agenda.DistanciaGeocercaMts,
                EstadoAgendaNombre = agenda.EstadoAgenda?.Nombre ?? string.Empty,
            };

            await _eventoPublisher.VisitaIniciadaAsync(tenantId, visita, cancellationToken);

            if (agenda.DentroGeocerca == false)
            {
                await _eventoPublisher.AlertaGeocercaAsync(tenantId, new AlertaTorreDto
                {
                    Tipo = "Geocerca",
                    Severidad = "warning",
                    Mensaje = $"Visita iniciada fuera de la geocerca del cliente {clienteNombre} (distancia {agenda.DistanciaGeocercaMts ?? 0:N0} m).",
                    VisitaId = agenda.Id,
                    RutaId = ruta.Id,
                    GestorId = ruta.GestorId,
                    GestorNombre = gestorNombre,
                    ClienteNombre = clienteNombre,
                    Fecha = DateTime.UtcNow,
                    Latitud = agenda.UbicacionInicio.GetLatitud(),
                    Longitud = agenda.UbicacionInicio.GetLongitud(),
                }, cancellationToken);
            }
        }

        private async Task PublishVisitaFinalizadaAsync(RutaVisita ruta, AgendaGestion agenda, CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");

            await _eventoPublisher.VisitaFinalizadaAsync(tenantId, new VisitaFinalizadaDto
            {
                VisitaId = agenda.Id,
                RutaId = ruta.Id,
                GestorId = ruta.GestorId,
                GestorNombre = await ObtenerGestorNombreAsync(ruta.GestorId, cancellationToken),
                ClienteNombre = agenda.GestionCobranza?.Prestamo?.Cliente?.NombreCompleto
                    ?? agenda.GestionCliente?.Cliente?.NombreCompleto
                    ?? string.Empty,
                PrestamoCodigo = agenda.GestionCobranza?.Prestamo?.Codigo ?? agenda.GestionCliente?.Prestamo?.Codigo,
                FechaInicio = agenda.FechaInicio ?? agenda.FechaFin ?? DateTime.UtcNow,
                FechaFin = agenda.FechaFin ?? DateTime.UtcNow,
                DuracionMinutos = agenda.FechaInicio.HasValue && agenda.FechaFin.HasValue
                    ? Math.Round((agenda.FechaFin.Value - agenda.FechaInicio.Value).TotalMinutes, 1)
                    : 0,
                Resultado = agenda.Resultado ?? string.Empty,
                DentroGeocerca = agenda.DentroGeocerca,
                RegistroPago = agenda.PagoId.HasValue,
            }, cancellationToken);
        }

        private async Task<string> ObtenerGestorNombreAsync(string gestorId, CancellationToken cancellationToken)
        {
            var gestor = await _gestorRepo.GetByAuthUserIdAsync(gestorId, cancellationToken);
            return gestor?.NombreCompleto ?? gestorId;
        }

        private async Task<Dictionary<Guid, DateTime>> GetFechasVencimientoAsync(IEnumerable<RutaVisita> rutas, CancellationToken cancellationToken)
        {
            var ids = rutas
                .SelectMany(r => r.Visitas)
                .Select(v => v.GestionCobranza?.PrestamoId ?? v.GestionCliente?.PrestamoId)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToList();

            return ids.Count == 0
                ? new Dictionary<Guid, DateTime>()
                : await _rutaRepo.GetFechasVencimientoPendientesAsync(ids, cancellationToken);
        }

        private async Task<Dictionary<Guid, DateTime>> GetFechasVencimientoAsync(AgendaGestion agenda, CancellationToken cancellationToken)
        {
            var prestamoId = agenda.GestionCobranza?.PrestamoId ?? agenda.GestionCliente?.PrestamoId;
            return prestamoId.HasValue
                ? await _rutaRepo.GetFechasVencimientoPendientesAsync([prestamoId.Value], cancellationToken)
                : new Dictionary<Guid, DateTime>();
        }

        private async Task<RutaVisita> FindRutaByAgendaIdAsync(Guid agendaId, CancellationToken cancellationToken)
        {
            var rutas = await _rutaRepo.GetAllAsync(cancellationToken);
            foreach (var ruta in rutas)
            {
                var full = await _rutaRepo.GetWithVisitasAsync(ruta.Id, false, cancellationToken);
                if (full!.Visitas.Any(v => v.Id == agendaId))
                    return full;
            }
            throw new InvalidOperationException("Visita no encontrada en ninguna ruta");
        }

        private static RutaVisitaDto MapToRutaDto(RutaVisita r, Dictionary<string, string>? names = null, bool incluirPrestamo = false, IReadOnlyDictionary<Guid, DateTime>? fechasVencimiento = null)
        {
            var gestorNombre = r.GestorId;
            if (names is not null && names.TryGetValue(r.GestorId, out var name))
            {
                gestorNombre = name;
            }

            return new RutaVisitaDto
            {
                Id = r.Id,
                GestorId = r.GestorId,
                GestorNombre = gestorNombre,
                Nombre = r.Nombre,
                Fecha = r.Fecha,
                EstadoRutaId = r.EstadoRutaId,
                EstadoRutaNombre = r.EstadoRuta?.Nombre ?? string.Empty,
                EsRutaCobroAutomatica = r.EsRutaCobroAutomatica,
                CreatedAt = r.CreatedAt,
                Visitas = r.Visitas?.Select(v => MapToAgendaDto(v, incluirPrestamo, fechasVencimiento)).ToList() ?? [],
            };
        }

        private static AgendaGestionDto MapToAgendaDto(AgendaGestion a, bool incluirPrestamo = false, IReadOnlyDictionary<Guid, DateTime>? fechasVencimiento = null)
        {
            var prestamoId = a.GestionCobranza?.PrestamoId ?? a.GestionCliente?.PrestamoId;
            return new AgendaGestionDto
            {
                Id = a.Id,
                GestionCobranzaId = a.GestionCobranzaId,
                GestionClienteId = a.GestionClienteId,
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
                Resultado = a.Resultado,
                PersonaContacto = a.PersonaContacto,
                FirmaBase64 = a.FirmaBase64,
                FirmaObjectKey = a.FirmaObjectKey,
                FirmaUrl = a.FirmaUrl,
                EvidenciaFotografica = a.EvidenciaFotografica,
                EvidenciaObjectKey = a.EvidenciaObjectKey,
                EvidenciaUrl = a.EvidenciaUrl,
                DentroGeocerca = a.DentroGeocerca,
                DistanciaGeocercaMts = a.DistanciaGeocercaMts,
                DuracionMinutos = a.FechaInicio.HasValue && a.FechaFin.HasValue
                    ? Math.Round((a.FechaFin.Value - a.FechaInicio.Value).TotalMinutes, 1)
                    : null,
                RegistroGestionId = a.RegistroGestionId,
                PagoId = a.PagoId,
                PrestamoId = prestamoId,
                FechaVencimiento = prestamoId.HasValue && fechasVencimiento is not null && fechasVencimiento.TryGetValue(prestamoId.Value, out var fechaVencida) ? fechaVencida : null,
                GestionEstadoNombre = a.GestionCobranza?.Estado?.Nombre
                    ?? a.GestionCliente?.Prestamo?.GestionCobranza?.Estado?.Nombre,
                ClienteNombre = a.GestionCobranza?.Prestamo?.Cliente?.NombreCompleto
                    ?? a.GestionCliente?.Cliente?.NombreCompleto,
                DireccionCliente = a.GestionCobranza?.Prestamo?.Cliente?.Direccion
                    ?? a.GestionCliente?.Cliente?.Direccion,
                TelefonoCliente = a.GestionCobranza?.Prestamo?.Cliente?.Telefono
                    ?? a.GestionCliente?.Cliente?.Telefono,
                ClienteActivo = a.GestionCobranza?.Prestamo?.Cliente?.IsActive
                    ?? a.GestionCliente?.Cliente?.IsActive,
                Registros = a.Registros?.Select(MapRegistroDto).ToList(),
                Prestamo = incluirPrestamo ? MapPrestamoResumen(a) : null,
            };
        }

        private static PrestamoDetalleDto? MapPrestamoResumen(AgendaGestion a)
        {
            var p = a.GestionCobranza?.Prestamo ?? a.GestionCliente?.Prestamo;
            if (p is null) return null;

            var cliente = a.GestionCobranza?.Prestamo?.Cliente ?? a.GestionCliente?.Cliente;
            return new PrestamoDetalleDto
            {
                Id = p.Id,
                Codigo = p.Codigo,
                SolicitudId = p.SolicitudId ?? Guid.Empty,
                ClienteId = p.ClienteId,
                ClienteNombre = cliente?.NombreCompleto ?? string.Empty,
                ClienteDocumento = cliente?.NumeroDocumento ?? string.Empty,
                ClienteTelefono = cliente?.Telefono ?? string.Empty,
                ClienteDireccion = cliente?.Direccion ?? string.Empty,
                TipoPrestamoId = p.TipoPrestamoId,
                TipoPrestamoNombre = p.TipoPrestamo?.Nombre ?? string.Empty,
                MontoAprobado = p.MontoAprobado,
                TasaInteres = p.TasaInteres,
                PlazoMeses = p.PlazoMeses,
                FechaDesembolso = p.FechaDesembolso,
                FechaVencimiento = p.FechaVencimiento,
                SaldoPendiente = p.SaldoPendiente,
                SaldoCapital = p.SaldoCapital,
                EstadoId = p.EstadoId,
                EstadoNombre = p.Estado?.Nombre ?? string.Empty,
                MonedaId = p.MonedaId,
                MonedaCodigo = p.Moneda?.Codigo ?? string.Empty,
                MonedaSimbolo = p.Moneda?.Simbolo ?? string.Empty,
                PlanPagos = (p.PlanPagos ?? [])
                    .OrderBy(c => c.NumeroCuota)
                    .Select(c => new PlanPagoDto
                    {
                        NumeroCuota = c.NumeroCuota,
                        FechaVencimiento = c.FechaVencimiento,
                        MontoCuota = c.MontoCuota,
                        Capital = c.Capital,
                        Interes = c.Interes,
                        SaldoRestante = c.SaldoRestante ?? 0,
                        EstadoCuotaId = c.EstadoCuotaId,
                        EstadoCuotaNombre = c.EstadoCuota?.Nombre ?? string.Empty,
                    })
                    .ToList(),
                PlanPagosResumido = true,
            };
        }

        private static RegistroGestionDto MapRegistroDto(RegistroGestion r)
        {
            return new RegistroGestionDto
            {
                Id = r.Id,
                GestionCobranzaId = r.GestionCobranzaId,
                GestionClienteId = r.GestionClienteId,
                TipoGestionId = r.TipoGestionId,
                TipoGestionNombre = r.TipoGestion?.Nombre ?? string.Empty,
                FechaGestion = r.FechaGestion,
                FechaInicio = r.FechaInicio,
                DuracionMinutos = r.FechaInicio.HasValue
                    ? Math.Round((r.FechaGestion - r.FechaInicio.Value).TotalMinutes, 1)
                    : null,
                Resultado = r.Resultado,
                Notas = r.Notas,
                PersonaContacto = r.PersonaContacto,
                FirmaBase64 = r.FirmaBase64,
                FirmaObjectKey = r.FirmaObjectKey,
                FirmaUrl = r.FirmaUrl,
                EvidenciaFotografica = r.EvidenciaFotografica,
                EvidenciaObjectKey = r.EvidenciaObjectKey,
                EvidenciaUrl = r.EvidenciaUrl,
                Latitud = r.Ubicacion.GetLatitud(),
                Longitud = r.Ubicacion.GetLongitud(),
                CreatedAt = r.CreatedAt,
            };
        }

        private static void ValidarVisitaEnCurso(AgendaGestion agenda)
        {
            if (agenda.EstadoAgenda?.Nombre != "EnCurso")
                throw new InvalidOperationException("Solo se pueden registrar actividades en visitas en curso");
        }
    }
}
