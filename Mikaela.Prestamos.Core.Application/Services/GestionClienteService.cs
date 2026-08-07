using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class GestionClienteService : IGestionClienteService
    {
        private readonly IGestionClienteRepository _gestionRepo;
        private readonly IClienteRepository _clienteRepo;
        private readonly IPrestamoRepository _prestamoRepo;
        private readonly IGestorCobranzaRepository _gestorRepo;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;

        public GestionClienteService(
            IGestionClienteRepository gestionRepo,
            IClienteRepository clienteRepo,
            IPrestamoRepository prestamoRepo,
            IGestorCobranzaRepository gestorRepo,
            ICatalogoLookup catalogoLookup,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo)
        {
            _gestionRepo = gestionRepo;
            _clienteRepo = clienteRepo;
            _prestamoRepo = prestamoRepo;
            _gestorRepo = gestorRepo;
            _catalogoLookup = catalogoLookup;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
        }

        public async Task<List<GestionClienteDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            List<GestionCliente> gestiones;

            if (_currentUser.Permissions.Contains("Cobranza.ReadAll"))
            {
                gestiones = await _gestionRepo.GetAllAsync(cancellationToken);
            }
            else
            {
                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                gestiones = await _gestionRepo.GetAllAsync(g =>
                    g.GestorId == _currentUser.UserId || ids.Contains(g.GestorId), cancellationToken);
            }

            return gestiones.Select(MapToDto).ToList();
        }

        public async Task<GestionClienteDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var gestion = await _gestionRepo.GetWithDetailsAsync(id, cancellationToken);
            return gestion is null ? null : MapToDto(gestion);
        }

        public async Task<List<GestionClienteDto>> GetByClienteAsync(Guid clienteId, CancellationToken cancellationToken = default)
        {
            var gestiones = await _gestionRepo.GetByClienteAsync(clienteId, cancellationToken);
            return gestiones.Select(MapToDto).ToList();
        }

        public async Task<List<GestionClienteDto>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default)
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

        public async Task<List<GestionClienteDto>> GetPendientesAsync(CancellationToken cancellationToken = default)
        {
            var gestiones = await _gestionRepo.GetPendientesAsync(cancellationToken);
            return gestiones.Select(MapToDto).ToList();
        }

        public async Task<GestionClienteDto> CreateAsync(CreateGestionClienteRequest request, CancellationToken cancellationToken = default)
        {
            var cliente = await _clienteRepo.GetByIdAsync(request.ClienteId, cancellationToken)
                ?? throw new InvalidOperationException("Cliente no encontrado");

            var tipoGestion = await _catalogoLookup.GetByIdAsync<TipoGestion>(request.TipoGestionId, cancellationToken)
                ?? throw new InvalidOperationException("Tipo de gestión no encontrado");

            if (request.PrestamoId.HasValue)
            {
                var prestamo = await _prestamoRepo.GetByIdAsync(request.PrestamoId.Value, cancellationToken);
                if (prestamo is null)
                    throw new InvalidOperationException("Préstamo no encontrado");
            }

            var estado = request.EstadoId.HasValue
                ? await _catalogoLookup.GetByIdAsync<EstadoGestionCliente>(request.EstadoId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Estado de gestión no encontrado")
                : await _catalogoLookup.GetByNameAsync<EstadoGestionCliente>("Pendiente", cancellationToken);

            var gestor = await _gestorRepo.GetByAuthUserIdAsync(request.GestorId, cancellationToken);

            var gestion = new GestionCliente
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                ClienteId = request.ClienteId,
                PrestamoId = request.PrestamoId,
                TipoGestionId = request.TipoGestionId,
                EstadoId = estado.Id,
                GestorId = request.GestorId,
                GestorNombre = gestor?.NombreCompleto ?? request.GestorId,
                FechaProgramada = request.FechaProgramada,
                FechaAsignacion = DateTime.UtcNow,
                Direccion = request.Direccion,
                Ubicacion = request.Latitud.ToPoint(request.Longitud),
                Notas = request.Notas,
                Prioridad = request.Prioridad,
                CreatedBy = _currentUser.UserId,
            };

            await _gestionRepo.AddAsync(gestion, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(gestion);
        }

        public async Task<GestionClienteDto?> UpdateAsync(Guid id, UpdateGestionClienteRequest request, CancellationToken cancellationToken = default)
        {
            var gestion = await _gestionRepo.GetWithDetailsAsync(id, cancellationToken);
            if (gestion is null) return null;

            if (request.TipoGestionId.HasValue)
                gestion.TipoGestionId = request.TipoGestionId.Value;

            if (request.EstadoId.HasValue)
            {
                var estado = await _catalogoLookup.GetByIdAsync<EstadoGestionCliente>(request.EstadoId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Estado de gestión no encontrado");
                gestion.EstadoId = estado.Id;

                if (estado.Nombre == "Atendida")
                    gestion.FechaEjecucion = DateTime.UtcNow;
                else if (estado.Nombre == "EnCurso" && !gestion.FechaEjecucion.HasValue)
                    gestion.FechaEjecucion = null;
            }

            if (!string.IsNullOrWhiteSpace(request.GestorId) && request.GestorId != gestion.GestorId)
            {
                var gestor = await _gestorRepo.GetByAuthUserIdAsync(request.GestorId, cancellationToken);
                gestion.GestorId = request.GestorId;
                gestion.GestorNombre = gestor?.NombreCompleto ?? request.GestorId;
                gestion.FechaAsignacion = DateTime.UtcNow;
            }

            if (request.FechaProgramada.HasValue)
                gestion.FechaProgramada = request.FechaProgramada.Value;

            if (request.Direccion is not null)
                gestion.Direccion = request.Direccion;

            if (request.Latitud.HasValue || request.Longitud.HasValue)
                gestion.Ubicacion = request.Latitud.ToPoint(request.Longitud);

            if (request.Notas is not null)
                gestion.Notas = request.Notas;

            if (request.Prioridad.HasValue)
                gestion.Prioridad = request.Prioridad.Value;

            gestion.UpdatedAt = DateTime.UtcNow;
            gestion.UpdatedBy = _currentUser.UserId;

            _gestionRepo.Update(gestion);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(gestion);
        }

        private static GestionClienteDto MapToDto(GestionCliente g)
        {
            return new GestionClienteDto
            {
                Id = g.Id,
                ClienteId = g.ClienteId,
                ClienteNombre = g.Cliente?.NombreCompleto ?? string.Empty,
                ClienteDocumento = g.Cliente?.NumeroDocumento ?? string.Empty,
                PrestamoId = g.PrestamoId,
                PrestamoCodigo = g.Prestamo?.Codigo,
                TipoGestionId = g.TipoGestionId,
                TipoGestionNombre = g.TipoGestion?.Nombre ?? string.Empty,
                EstadoId = g.EstadoId,
                EstadoNombre = g.Estado?.Nombre ?? string.Empty,
                GestorId = g.GestorId,
                GestorNombre = g.GestorNombre ?? g.GestorId,
                FechaProgramada = g.FechaProgramada,
                FechaAsignacion = g.FechaAsignacion,
                FechaEjecucion = g.FechaEjecucion,
                Direccion = g.Direccion,
                Latitud = g.Ubicacion.GetLatitud(),
                Longitud = g.Ubicacion.GetLongitud(),
                Notas = g.Notas,
                Prioridad = g.Prioridad,
                CreatedAt = g.CreatedAt,
            };
        }
    }
}
