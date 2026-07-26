using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class SupervisorService : ISupervisorService
    {
        private readonly ISupervisorRepository _supervisorRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;

        public SupervisorService(
            ISupervisorRepository supervisorRepo,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext)
        {
            _supervisorRepo = supervisorRepo;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
        }

        public async Task<List<SupervisorDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var supervisores = await _supervisorRepo.GetAllAsync(cancellationToken);
            return supervisores.Select(MapToDto).ToList();
        }

        public async Task<SupervisorDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var supervisor = await _supervisorRepo.GetByIdAsync(id, cancellationToken);
            return supervisor is null ? null : MapToDto(supervisor);
        }

        public async Task<SupervisorDto> CreateAsync(CreateSupervisorRequest request, CancellationToken cancellationToken = default)
        {
            var exists = await _supervisorRepo.GetByAuthUserIdAsync(request.AuthUserId, cancellationToken);
            if (exists is not null)
                throw new InvalidOperationException("Ya existe un supervisor con ese AuthUserId");

            var supervisor = new Supervisor
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                AuthUserId = request.AuthUserId,
                NombreCompleto = request.NombreCompleto,
                Telefono = request.Telefono,
                Email = request.Email,
            };

            await _supervisorRepo.AddAsync(supervisor, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(supervisor);
        }

        public async Task<SupervisorDto?> UpdateAsync(Guid id, UpdateSupervisorRequest request, CancellationToken cancellationToken = default)
        {
            var supervisor = await _supervisorRepo.GetByIdAsync(id, cancellationToken);
            if (supervisor is null) return null;

            if (request.NombreCompleto is not null)
                supervisor.NombreCompleto = request.NombreCompleto;
            if (request.Telefono is not null)
                supervisor.Telefono = request.Telefono;
            if (request.Email is not null)
                supervisor.Email = request.Email;

            supervisor.UpdatedAt = DateTime.UtcNow;
            _supervisorRepo.Update(supervisor);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(supervisor);
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var supervisor = await _supervisorRepo.GetByIdAsync(id, cancellationToken);
            if (supervisor is null) return false;

            supervisor.IsActive = false;
            supervisor.UpdatedAt = DateTime.UtcNow;
            _supervisorRepo.Update(supervisor);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static SupervisorDto MapToDto(Supervisor s)
        {
            return new SupervisorDto
            {
                Id = s.Id,
                AuthUserId = s.AuthUserId,
                NombreCompleto = s.NombreCompleto,
                Telefono = s.Telefono,
                Email = s.Email,
                IsActive = s.IsActive,
            };
        }
    }
}
