using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class ClienteService : IClienteService
    {
        private readonly IClienteRepository _clienteRepository;
        private readonly IGestorCobranzaRepository _gestorRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;
        private readonly PrestamosDbContext _context;

        public ClienteService(IClienteRepository clienteRepository, IGestorCobranzaRepository gestorRepo, IUnitOfWork unitOfWork, ITenantContext tenantContext, ICurrentUserContext currentUser, IUserSupervisionAssignmentRepository supervisorRepo, PrestamosDbContext context)
        {
            _clienteRepository = clienteRepository;
            _gestorRepo = gestorRepo;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
            _context = context;
        }

        /// <summary>
        /// Listado paginado y filtrado para la interfaz de administración. La búsqueda
        /// coincide con nombre, documento, teléfono o correo (ILIKE en base de datos, no
        /// en memoria). El recorte por permisos es el mismo del listado completo. El
        /// filtro de estado distingue activos de inactivos: "eliminar" un cliente no lo
        /// borra, lo marca IsActive = false.
        /// </summary>
        public async Task<ClienteListPagedDto> GetAllPagedAsync(ClienteFiltrosDto filtros, CancellationToken cancellationToken = default)
        {
            var query = _context.Clientes
                .Include(c => c.TipoDocumento)
                .AsQueryable();

            if (!_currentUser.Permissions.Contains("Clientes.ReadAll"))
            {
                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                query = query.Where(c => c.GestorId == _currentUser.UserId || (c.GestorId != null && ids.Contains(c.GestorId)));
            }

            if (!string.IsNullOrWhiteSpace(filtros.Buscar))
            {
                var patron = $"%{filtros.Buscar.Trim()}%";
                query = query.Where(c =>
                    EF.Functions.ILike(c.NombreCompleto, patron) ||
                    EF.Functions.ILike(c.NumeroDocumento, patron) ||
                    (c.Telefono != null && EF.Functions.ILike(c.Telefono, patron)) ||
                    (c.Email != null && EF.Functions.ILike(c.Email, patron)));
            }

            if (filtros.GestorId.HasValue)
                query = query.Where(c => c.GestorId == filtros.GestorId.Value.ToString());

            if (filtros.Activos.HasValue)
                query = query.Where(c => c.IsActive == filtros.Activos.Value);

            var pagina = Math.Max(1, filtros.Pagina);
            var tamanoPagina = Math.Clamp(filtros.TamanoPagina, 1, 200);

            var totalRegistros = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(c => c.CreatedAt)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var gestores = await _gestorRepo.GetAllAsync(cancellationToken);
            var gestorLookup = gestores.ToDictionary(g => g.AuthUserId, g => g.NombreCompleto, StringComparer.Ordinal);

            var dtos = new List<ClienteDto>();
            foreach (var cliente in items)
                dtos.Add(await MapToDtoAsync(cliente, gestorLookup, cancellationToken));

            return new ClienteListPagedDto
            {
                Items = dtos,
                Pagina = pagina,
                TamanoPagina = tamanoPagina,
                TotalRegistros = totalRegistros,
                TotalPaginas = totalRegistros == 0 ? 1 : (int)Math.Ceiling(totalRegistros / (double)tamanoPagina),
            };
        }

        public async Task<List<ClienteDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
            var clientes = _currentUser.Permissions.Contains("Clientes.ReadAll")
                ? await _clienteRepository.GetAllAsync(cancellationToken)
                : await _clienteRepository.GetAllAsync(c => c.GestorId == _currentUser.UserId || (c.GestorId != null && ids.Contains(c.GestorId)), cancellationToken);

            var gestores = await _gestorRepo.GetAllAsync(cancellationToken);
            var gestorLookup = gestores.ToDictionary(g => g.AuthUserId, g => g.NombreCompleto, StringComparer.Ordinal);

            var results = new List<ClienteDto>();
            foreach (var c in clientes)
                results.Add(await MapToDtoAsync(c, gestorLookup, cancellationToken));
            return results;
        }

        public async Task<ClienteDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var cliente = await _clienteRepository.GetByIdAsync(id, cancellationToken);
            return cliente is null ? null : await MapToDtoAsync(cliente, null, cancellationToken);
        }

        public async Task<ClienteDto?> FindByDocumentoAsync(Guid tipoDocumentoId, string numeroDocumento, CancellationToken cancellationToken = default)
        {
            var cliente = await _clienteRepository.GetByDocumentoAsync(tipoDocumentoId, numeroDocumento, cancellationToken);
            return cliente is null ? null : await MapToDtoAsync(cliente, null, cancellationToken);
        }

        public async Task<ClienteDto> CreateAsync(CreateClienteRequest request, CancellationToken cancellationToken = default)
        {
            var exists = await _clienteRepository.ExistsByDocumentoAsync(
                request.TipoDocumentoId, request.NumeroDocumento, cancellationToken);
            if (exists)
                throw new InvalidOperationException("Ya existe un cliente con ese tipo y número de documento");

            var cliente = new Cliente
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                NombreCompleto = request.NombreCompleto,
                GestorId = request.GestorId ?? _currentUser.UserId,
                TipoDocumentoId = request.TipoDocumentoId,
                NumeroDocumento = request.NumeroDocumento,
                TipoPersonaId = request.TipoPersonaId,
                Email = request.Email,
                Telefono = request.Telefono,
                Direccion = request.Direccion,
                Ubicacion = request.Latitud.ToPoint(request.Longitud),
                EsNacional = request.EsNacional,
                ClasificacionId = request.ClasificacionId,
            };

            await _clienteRepository.AddAsync(cliente, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await MapToDtoAsync(cliente, null, cancellationToken);
        }

        public async Task<ClienteDto?> UpdateAsync(Guid id, UpdateClienteRequest request, CancellationToken cancellationToken = default)
        {
            var cliente = await _clienteRepository.GetByIdAsync(id, cancellationToken);
            if (cliente is null) return null;

            if (request.NombreCompleto is not null)
                cliente.NombreCompleto = request.NombreCompleto;
            if (request.TipoDocumentoId.HasValue)
                cliente.TipoDocumentoId = request.TipoDocumentoId.Value;
            if (request.NumeroDocumento is not null)
                cliente.NumeroDocumento = request.NumeroDocumento;
            if (request.TipoPersonaId.HasValue)
                cliente.TipoPersonaId = request.TipoPersonaId.Value;
            if (request.Email is not null)
                cliente.Email = request.Email;
            if (request.Telefono is not null)
                cliente.Telefono = request.Telefono;
            if (request.Direccion is not null)
                cliente.Direccion = request.Direccion;
            if (request.Latitud.HasValue || request.Longitud.HasValue)
                cliente.Ubicacion = request.Latitud.ToPoint(request.Longitud);
            if (request.ClasificacionId is not null)
                cliente.ClasificacionId = request.ClasificacionId;
            if (request.EsNacional.HasValue)
                cliente.EsNacional = request.EsNacional.Value;
            if (request.GestorId is not null)
                cliente.GestorId = request.GestorId;

            cliente.UpdatedAt = DateTime.UtcNow;
            _clienteRepository.Update(cliente);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await MapToDtoAsync(cliente, null, cancellationToken);
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var cliente = await _clienteRepository.GetByIdAsync(id, cancellationToken);
            if (cliente is null) return false;

            cliente.IsActive = false;
            cliente.UpdatedAt = DateTime.UtcNow;
            _clienteRepository.Update(cliente);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<ClienteDto?> AssignGestorAsync(Guid id, string gestorId, CancellationToken cancellationToken = default)
        {
            var cliente = await _clienteRepository.GetByIdAsync(id, cancellationToken);
            if (cliente is null) return null;

            cliente.GestorId = gestorId;
            cliente.UpdatedAt = DateTime.UtcNow;
            _clienteRepository.Update(cliente);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await MapToDtoAsync(cliente, null, cancellationToken);
        }

        private async Task<ClienteDto> MapToDtoAsync(Cliente cliente, Dictionary<string, string>? gestorLookup = null, CancellationToken cancellationToken = default)
        {
            var gestorNombre = cliente.GestorId != null
                ? gestorLookup?.GetValueOrDefault(cliente.GestorId)
                    ?? (await _gestorRepo.GetByAuthUserIdAsync(cliente.GestorId, cancellationToken))?.NombreCompleto
                : null;

            return new ClienteDto
            {
                Id = cliente.Id,
                NombreCompleto = cliente.NombreCompleto,
                TipoDocumentoId = cliente.TipoDocumentoId,
                TipoDocumentoNombre = cliente.TipoDocumento?.Nombre ?? string.Empty,
                NumeroDocumento = cliente.NumeroDocumento,
                TipoPersonaId = cliente.TipoPersonaId,
                TipoPersonaNombre = cliente.TipoPersona?.Nombre ?? string.Empty,
                Email = cliente.Email,
                Telefono = cliente.Telefono,
                Direccion = cliente.Direccion,
                Latitud = cliente.Ubicacion.GetLatitud(),
                Longitud = cliente.Ubicacion.GetLongitud(),
                ClasificacionId = cliente.ClasificacionId,
                ClasificacionNombre = cliente.Clasificacion?.Nombre,
                EsNacional = cliente.EsNacional,
                GestorId = cliente.GestorId,
                GestorNombre = gestorNombre,
                IsActive = cliente.IsActive,
                CreatedAt = cliente.CreatedAt,
            };
        }
    }
}
