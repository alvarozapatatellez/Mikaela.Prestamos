using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class ClienteService : IClienteService
    {
        private readonly IClienteRepository _clienteRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;

        public ClienteService(IClienteRepository clienteRepository, IUnitOfWork unitOfWork, ITenantContext tenantContext)
        {
            _clienteRepository = clienteRepository;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
        }

        public async Task<List<ClienteDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var clientes = await _clienteRepository.GetAllAsync(cancellationToken);
            return clientes.Select(MapToDto).ToList();
        }

        public async Task<ClienteDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var cliente = await _clienteRepository.GetByIdAsync(id, cancellationToken);
            return cliente is null ? null : MapToDto(cliente);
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

            return MapToDto(cliente);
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

            cliente.UpdatedAt = DateTime.UtcNow;
            _clienteRepository.Update(cliente);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(cliente);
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

        private static ClienteDto MapToDto(Cliente cliente)
        {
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
                IsActive = cliente.IsActive,
                CreatedAt = cliente.CreatedAt,
            };
        }
    }
}
