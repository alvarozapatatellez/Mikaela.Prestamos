using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class GestionCobranzaService : IGestionCobranzaService
    {
        private readonly IGestionCobranzaRepository _gestionRepo;
        private readonly IRegistroGestionRepository _registroRepo;
        private readonly IPrestamoRepository _prestamoRepo;
        private readonly IGestorCobranzaRepository _gestorRepo;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;
        private readonly INotificacionService _notificacionService;

        public GestionCobranzaService(
            IGestionCobranzaRepository gestionRepo,
            IRegistroGestionRepository registroRepo,
            IPrestamoRepository prestamoRepo,
            IGestorCobranzaRepository gestorRepo,
            ICatalogoLookup catalogoLookup,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo,
            INotificacionService notificacionService)
        {
            _gestionRepo = gestionRepo;
            _registroRepo = registroRepo;
            _prestamoRepo = prestamoRepo;
            _gestorRepo = gestorRepo;
            _catalogoLookup = catalogoLookup;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
            _notificacionService = notificacionService;
        }

        public async Task<List<GestionCobranzaDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            List<GestionCobranza> gestiones;

            if (_currentUser.Permissions.Contains("Cobranza.ReadAll"))
            {
                gestiones = await _gestionRepo.GetAllAsync(cancellationToken);
            }
            else
            {
                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                gestiones = await _gestionRepo.GetAllAsync(g =>
                    g.GestorId == _currentUser.UserId || (g.GestorId != null && ids.Contains(g.GestorId)), cancellationToken);
            }

            var prestamosYaDesembolsados = await _registroRepo.GetPrestamoIdsConDesembolsoAsync(cancellationToken);
            var filtradas = gestiones
                .Where(g => !(g.Estado?.Nombre == "PendienteDesembolso" && prestamosYaDesembolsados.Contains(g.PrestamoId)))
                .ToList();

            return filtradas.Select(MapToDto).ToList();
        }

        public async Task<GestionCobranzaDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var gestion = await _gestionRepo.GetWithDetailsAsync(id, cancellationToken);
            return gestion is null ? null : MapToDto(gestion);
        }

        public async Task<List<GestionCobranzaDto>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default)
        {
            if (!_currentUser.Permissions.Contains("Cobranza.ReadAll"))
            {
                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                if (gestorId != _currentUser.UserId && !ids.Contains(gestorId))
                    return [];
            }

            var gestiones = await _gestionRepo.GetByGestorAsync(gestorId, cancellationToken);
            return gestiones.Select(MapToDto).ToList();
        }

        public async Task<List<GestionCobranzaDto>> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default)
        {
            if (!_currentUser.Permissions.Contains("Cobranza.ReadAll"))
            {
                var prestamo = await _prestamoRepo.GetByIdAsync(prestamoId, cancellationToken);
                if (prestamo is null) return [];

                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                if (prestamo.GestorId != _currentUser.UserId && (prestamo.GestorId == null || !ids.Contains(prestamo.GestorId)))
                    return [];
            }

            var gestiones = await _gestionRepo.GetByPrestamoAsync(prestamoId, cancellationToken);
            return gestiones.Select(MapToDto).ToList();
        }

        public async Task<GestionCobranzaDto> CreateAsync(CreateGestionCobranzaRequest request, CancellationToken cancellationToken = default)
        {
            var prestamo = await _prestamoRepo.GetByIdAsync(request.PrestamoId, cancellationToken)
                ?? throw new InvalidOperationException("Préstamo no encontrado");

            var gestor = await _gestorRepo.GetByAuthUserIdAsync(request.GestorId, cancellationToken);

            EstadoGestionCobranza estado;
            if (request.EstadoId.HasValue)
                estado = await _catalogoLookup.GetByIdAsync<EstadoGestionCobranza>(request.EstadoId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Estado de gestión no encontrado");
            else
                estado = await _catalogoLookup.GetByNameAsync<EstadoGestionCobranza>("PendienteDesembolso", cancellationToken);

            var gestion = new GestionCobranza
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                PrestamoId = request.PrestamoId,
                GestorId = request.GestorId,
                GestorNombre = gestor?.NombreCompleto ?? request.GestorId,
                GestorCobranzaId = request.GestorCobranzaId ?? gestor?.Id,
                EstadoId = estado.Id,
                FechaAsignacion = DateTime.UtcNow,
                Notas = request.Notas,
                CreatedBy = _currentUser.UserId,
            };

            await _gestionRepo.AddAsync(gestion, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(gestion);
        }

        public async Task<GestionCobranzaDto?> AsignarGestorAsync(Guid id, AsignarGestorRequest request, CancellationToken cancellationToken = default)
        {
            var gestion = await _gestionRepo.GetWithDetailsAsync(id, cancellationToken);
            if (gestion is null) return null;

            var gestor = await _gestorRepo.GetByAuthUserIdAsync(request.GestorId, cancellationToken);
            gestion.GestorId = request.GestorId;
            gestion.GestorNombre = gestor?.NombreCompleto ?? request.GestorId;
            gestion.GestorCobranzaId = request.GestorCobranzaId ?? gestor?.Id;
            gestion.FechaAsignacion = DateTime.UtcNow;
            gestion.UpdatedAt = DateTime.UtcNow;
            gestion.UpdatedBy = _currentUser.UserId;

            var prestamo = await _prestamoRepo.GetByIdAsync(gestion.PrestamoId, cancellationToken);
            if (prestamo is not null)
            {
                prestamo.GestorId = request.GestorId;
                prestamo.UpdatedAt = DateTime.UtcNow;
                prestamo.UpdatedBy = _currentUser.UserId;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (!string.IsNullOrEmpty(request.GestorId))
            {
                var tenantId = _tenantContext.TenantId ?? Guid.Empty;
                await _notificacionService.CrearAsync(
                    tenantId,
                    request.GestorId,
                    "GestorAsignado",
                    $"Préstamo asignado - {gestion.Prestamo?.Codigo}",
                    $"Se te asignó el préstamo {gestion.Prestamo?.Codigo} del cliente {gestion.Prestamo?.Cliente?.NombreCompleto ?? "N/A"}.",
                    gestion.PrestamoId.ToString(),
                    cancellationToken);
            }

            return MapToDto(gestion);
        }

        public async Task<List<RegistroGestionDto>> GetRegistrosAsync(Guid gestionId, CancellationToken cancellationToken = default)
        {
            var registros = await _registroRepo.GetByGestionCobranzaAsync(gestionId, cancellationToken);
            return registros.Select(MapToRegistroDto).ToList();
        }

        private static GestionCobranzaDto MapToDto(GestionCobranza g)
        {
            return new GestionCobranzaDto
            {
                Id = g.Id,
                PrestamoId = g.PrestamoId,
                PrestamoCodigo = g.Prestamo?.Codigo ?? string.Empty,
                ClienteNombre = g.Prestamo?.Cliente?.NombreCompleto ?? string.Empty,
                MontoAprobado = g.Prestamo?.MontoAprobado ?? 0,
                FechaDesembolso = g.Prestamo?.FechaDesembolso ?? default,
                GestorId = g.GestorId,
                GestorNombre = g.GestorNombre ?? g.GestorId,
                GestorCobranzaId = g.GestorCobranzaId,
                EstadoId = g.EstadoId,
                EstadoNombre = g.Estado?.Nombre ?? string.Empty,
                FechaAsignacion = g.FechaAsignacion,
                Notas = g.Notas,
                CreatedAt = g.CreatedAt,
            };
        }

        private static RegistroGestionDto MapToRegistroDto(RegistroGestion r)
        {
            return new RegistroGestionDto
            {
                Id = r.Id,
                GestionCobranzaId = r.GestionCobranzaId,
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
                EvidenciaFotografica = r.EvidenciaFotografica,
                Latitud = r.Ubicacion.GetLatitud(),
                Longitud = r.Ubicacion.GetLongitud(),
                CreatedAt = r.CreatedAt,
            };
        }
    }
}
