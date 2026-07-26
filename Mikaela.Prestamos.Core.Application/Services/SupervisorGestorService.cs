using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class SupervisorGestorService : ISupervisorGestorService
    {
        private readonly IUserSupervisionAssignmentRepository _repository;
        private readonly IGestorCobranzaRepository _gestorRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;

        public SupervisorGestorService(
            IUserSupervisionAssignmentRepository repository,
            IGestorCobranzaRepository gestorRepo,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser)
        {
            _repository = repository;
            _gestorRepo = gestorRepo;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
        }

        public async Task<List<SupervisorAsignacionDto>> GetAllAssignmentsAsync(CancellationToken cancellationToken = default)
        {
            var items = await _repository.GetAllAssignmentsAsync(cancellationToken);
            return await MapToDtoAsync(items, cancellationToken);
        }

        public async Task<List<SupervisorAsignacionDto>> GetBySupervisorAsync(CancellationToken cancellationToken = default)
        {
            return await GetBySupervisorAsync(_currentUser.UserId, cancellationToken);
        }

        public async Task<List<SupervisorAsignacionDto>> GetBySupervisorAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default)
        {
            var items = await _repository.GetBySupervisorAsync(supervisorAuthUserId, cancellationToken);
            return await MapToDtoAsync(items, cancellationToken);
        }

        public async Task<List<string>> GetSupervisorsBySubordinateAsync(string subordinateAuthUserId, CancellationToken cancellationToken = default)
        {
            return await _repository.GetSupervisorAuthUserIdsAsync(subordinateAuthUserId, cancellationToken);
        }

        public async Task AssignGestorAsync(string supervisorAuthUserId, string subordinateAuthUserId, CancellationToken cancellationToken = default)
        {
            var exists = await _repository.ExistsAsync(supervisorAuthUserId, subordinateAuthUserId, cancellationToken);
            if (exists)
                throw new InvalidOperationException("El subordinado ya está asignado a este supervisor");

            var asignacion = new UserSupervisionAssignment
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                SupervisorAuthUserId = supervisorAuthUserId,
                SubordinateAuthUserId = subordinateAuthUserId,
                FechaAsignacion = DateTime.UtcNow,
            };

            await _repository.AddAsync(asignacion, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        public async Task RemoveAssignmentByUsersAsync(string supervisorAuthUserId, string subordinateAuthUserId, CancellationToken cancellationToken = default)
        {
            var assignments = await _repository.GetBySubordinateAsync(subordinateAuthUserId, cancellationToken);
            var assignment = assignments.FirstOrDefault(a => a.SupervisorAuthUserId == supervisorAuthUserId);
            if (assignment is null) return;

            _repository.Delete(assignment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        public async Task RemoveAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken = default)
        {
            var asignacion = await _repository.GetByIdAsync(assignmentId, cancellationToken);
            if (asignacion is null) return;

            _repository.Delete(asignacion);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<string>> GetSupervisedAuthUserIdsAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default)
        {
            return await _repository.GetSupervisedAuthUserIdsAsync(supervisorAuthUserId, cancellationToken);
        }

        public async Task<List<string>> GetAllSubordinateUserIdsRecursiveAsync(string supervisorAuthUserId, CancellationToken cancellationToken = default)
        {
            return await _repository.GetAllSubordinateAuthUserIdsRecursiveAsync(supervisorAuthUserId, cancellationToken);
        }

        private async Task<List<SupervisorAsignacionDto>> MapToDtoAsync(List<UserSupervisionAssignment> items, CancellationToken cancellationToken)
        {
            var subordinateIds = items.Select(i => i.SubordinateAuthUserId).ToList();
            var gestores = new List<GestorCobranza>();
            foreach (var sid in subordinateIds)
            {
                var gestor = await _gestorRepo.GetByAuthUserIdAsync(sid, cancellationToken);
                if (gestor is not null)
                    gestores.Add(gestor);
            }

            return items.Select(i => new SupervisorAsignacionDto
            {
                Id = i.Id,
                SupervisorAuthUserId = i.SupervisorAuthUserId,
                SubordinateAuthUserId = i.SubordinateAuthUserId,
                SubordinateNombre = gestores.FirstOrDefault(g => g.AuthUserId == i.SubordinateAuthUserId)?.NombreCompleto ?? i.SubordinateAuthUserId,
                FechaAsignacion = i.FechaAsignacion,
            }).ToList();
        }
    }
}
