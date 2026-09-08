using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class GestorCobranzaService : IGestorCobranzaService
    {
        private readonly IGestorCobranzaRepository _gestorRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;

        public GestorCobranzaService(
            IGestorCobranzaRepository gestorRepo,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext)
        {
            _gestorRepo = gestorRepo;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
        }

        public async Task<List<GestorCobranzaDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var gestores = await _gestorRepo.GetAllAsync(cancellationToken);
            return gestores.Select(MapToDto).ToList();
        }

        public async Task<GestorCobranzaDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var gestor = await _gestorRepo.GetByIdAsync(id, cancellationToken);
            return gestor is null ? null : MapToDto(gestor);
        }

        public async Task<GestorCobranzaDto> CreateAsync(CreateGestorCobranzaRequest request, CancellationToken cancellationToken = default)
        {
            var exists = await _gestorRepo.GetByAuthUserIdAsync(request.AuthUserId, cancellationToken);
            if (exists is not null)
                throw new InvalidOperationException("Ya existe un gestor con ese AuthUserId");

            var gestor = new GestorCobranza
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                AuthUserId = request.AuthUserId,
                NombreCompleto = request.NombreCompleto,
                Telefono = request.Telefono,
                Email = request.Email,
            };

            await _gestorRepo.AddAsync(gestor, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(gestor);
        }

        public async Task<GestorCobranzaDto?> UpdateAsync(Guid id, UpdateGestorCobranzaRequest request, CancellationToken cancellationToken = default)
        {
            var gestor = await _gestorRepo.GetByIdAsync(id, cancellationToken);
            if (gestor is null) return null;

            if (request.NombreCompleto is not null)
                gestor.NombreCompleto = request.NombreCompleto;
            if (request.Telefono is not null)
                gestor.Telefono = request.Telefono;
            if (request.Email is not null)
                gestor.Email = request.Email;

            if (!string.IsNullOrWhiteSpace(request.AuthUserId))
            {
                var existing = await _gestorRepo.GetByAuthUserIdAsync(request.AuthUserId, cancellationToken);
                if (existing is not null && existing.Id != id)
                    throw new InvalidOperationException("Ya existe otro gestor con ese AuthUserId");

                gestor.AuthUserId = request.AuthUserId;
            }

            gestor.UpdatedAt = DateTime.UtcNow;
            _gestorRepo.Update(gestor);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(gestor);
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var gestor = await _gestorRepo.GetByIdAsync(id, cancellationToken);
            if (gestor is null) return false;

            gestor.IsActive = false;
            gestor.UpdatedAt = DateTime.UtcNow;
            _gestorRepo.Update(gestor);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static GestorCobranzaDto MapToDto(GestorCobranza g)
        {
            return new GestorCobranzaDto
            {
                Id = g.Id,
                AuthUserId = g.AuthUserId,
                NombreCompleto = g.NombreCompleto,
                Telefono = g.Telefono,
                Email = g.Email,
                IsActive = g.IsActive,
            };
        }
    }
}
