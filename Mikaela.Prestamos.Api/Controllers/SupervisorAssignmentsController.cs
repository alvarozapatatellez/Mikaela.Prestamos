using Merakodesoft.Auth.ApiClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Api.Services;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Application.Services;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Route("api/supervisor-assignments")]
    [ApiController]
    [Authorize]
    public class SupervisorAssignmentsController : ControllerBase
    {
        private readonly ISupervisorGestorService _supervisorGestorService;
        private readonly IUserSupervisionAssignmentRepository _repo;
        private readonly ISubscriptionLimitService _limitService;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuthApiClient _auth;

        private const string SupervisorRoleName = "Supervisor";

        public SupervisorAssignmentsController(
            ISupervisorGestorService supervisorGestorService,
            IUserSupervisionAssignmentRepository repo,
            ISubscriptionLimitService limitService,
            ICurrentUserService currentUser,
            IAuthApiClient auth)
        {
            _supervisorGestorService = supervisorGestorService;
            _repo = repo;
            _limitService = limitService;
            _currentUser = currentUser;
            _auth = auth;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Supervisores_Read)]
        public async Task<ActionResult<List<SupervisorAsignacionDto>>> GetAll(CancellationToken cancellationToken)
        {
            var items = await _supervisorGestorService.GetAllAssignmentsAsync(cancellationToken);
            return Ok(ApiResponse<List<SupervisorAsignacionDto>>.Ok(items));
        }

        [HttpGet("by-supervisor/{supervisorAuthUserId}")]
        [Authorize(Policy = Permissions.Supervisores_Manage)]
        public async Task<ActionResult<List<SupervisorAsignacionDto>>> GetBySupervisor(string supervisorAuthUserId, CancellationToken cancellationToken)
        {
            var items = await _supervisorGestorService.GetBySupervisorAsync(supervisorAuthUserId, cancellationToken);
            return Ok(ApiResponse<List<SupervisorAsignacionDto>>.Ok(items));
        }

        [HttpGet("of-gestor/{gestorAuthUserId}")]
        [Authorize(Policy = Permissions.Supervisores_Read)]
        public async Task<ActionResult<List<SupervisorInfoDto>>> GetSupervisorsOfGestor(string gestorAuthUserId, CancellationToken cancellationToken)
        {
            var supervisorIds = await _supervisorGestorService.GetSupervisorsBySubordinateAsync(gestorAuthUserId, cancellationToken);

            var users = new List<SupervisorInfoDto>();
            foreach (var id in supervisorIds)
            {
                if (!Guid.TryParse(id, out var userId))
                    continue;

                try
                {
                    var userResult = await _auth.Users.GetByIdAsync(userId, cancellationToken);
                    var user = userResult.Data;
                    users.Add(new SupervisorInfoDto
                    {
                        AuthUserId = id,
                        FullName = user.FullName ?? user.UserName,
                        Email = user.Email,
                        UserName = user.UserName,
                    });
                }
                catch
                {
                    users.Add(new SupervisorInfoDto
                    {
                        AuthUserId = id,
                        FullName = "Usuario no encontrado",
                        Email = "",
                        UserName = "",
                    });
                }
            }

            return Ok(ApiResponse<List<SupervisorInfoDto>>.Ok(users));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Supervisores_Manage)]
        public async Task<ActionResult> AssignSubordinate([FromBody] AssignSupervisorGestorRequest request, CancellationToken cancellationToken)
        {
            if (!Guid.TryParse(request.SupervisorAuthUserId, out var supervisorUserId))
                return BadRequest(ApiResponse.Failure("SupervisorAuthUserId no válido", HttpContext.TraceIdentifier));

            // Validar que el supervisor tenga rol Supervisor
            try
            {
                var supervisorResult = await _auth.Users.GetByIdAsync(supervisorUserId, cancellationToken);
                var supervisor = supervisorResult.Data;
                if (supervisor.Roles == null || !supervisor.Roles.Contains(SupervisorRoleName, StringComparer.OrdinalIgnoreCase))
                    return BadRequest(ApiResponse.Failure($"El usuario seleccionado no tiene el rol '{SupervisorRoleName}'", HttpContext.TraceIdentifier));
            }
            catch
            {
                return BadRequest(ApiResponse.Failure("No se pudo verificar el rol del supervisor", HttpContext.TraceIdentifier));
            }

            var allowNesting = await _limitService.GetLimitAsync("Prestamos.AllowSupervisorOfSupervisor");
            if (allowNesting == 0)
            {
                var existingSubordinates = await _repo.GetSupervisedAuthUserIdsAsync(request.SubordinateAuthUserId, cancellationToken);
                if (existingSubordinates.Count > 0)
                    return BadRequest(ApiResponse.Failure("No se permite asignar como subordinado a un usuario que ya supervisa a otros", HttpContext.TraceIdentifier));
            }

            var maxDepth = await _limitService.GetLimitAsync("Prestamos.MaxSupervisionDepth");
            if (maxDepth.HasValue)
            {
                var currentDepth = await _repo.GetSupervisionDepthAsync(request.SupervisorAuthUserId, cancellationToken);
                if (currentDepth + 1 > maxDepth.Value)
                    return BadRequest(ApiResponse.Failure($"Se excede la profundidad máxima de supervisión ({maxDepth.Value})", HttpContext.TraceIdentifier));
            }

            var maxSupervisors = await _limitService.GetLimitAsync("Prestamos.MaxSupervisors");
            if (maxSupervisors.HasValue)
            {
                var isNewSupervisor = !await _repo.GetSupervisedAuthUserIdsAsync(request.SupervisorAuthUserId, cancellationToken).ContinueWith(t => t.Result.Count > 0);
                if (isNewSupervisor)
                {
                    var currentCount = await _repo.CountDistinctSupervisorsAsync(cancellationToken);
                    if (currentCount + 1 > maxSupervisors.Value)
                        return BadRequest(ApiResponse.Failure($"Se ha alcanzado el límite máximo de supervisores ({maxSupervisors.Value})", HttpContext.TraceIdentifier));
                }
            }

            await _supervisorGestorService.AssignGestorAsync(request.SupervisorAuthUserId, request.SubordinateAuthUserId, cancellationToken);
            return Ok(ApiResponse.Ok("Subordinado asignado exitosamente"));
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Permissions.Supervisores_Manage)]
        public async Task<ActionResult> RemoveAssignment(Guid id, CancellationToken cancellationToken)
        {
            await _supervisorGestorService.RemoveAssignmentAsync(id, cancellationToken);
            return Ok(ApiResponse.Ok("Asignación eliminada exitosamente"));
        }

        [HttpDelete("by-users")]
        [Authorize(Policy = Permissions.Supervisores_Manage)]
        public async Task<ActionResult> RemoveAssignmentByUsers([FromQuery] string supervisorAuthUserId, [FromQuery] string subordinateAuthUserId, CancellationToken cancellationToken)
        {
            await _supervisorGestorService.RemoveAssignmentByUsersAsync(supervisorAuthUserId, subordinateAuthUserId, cancellationToken);
            return Ok(ApiResponse.Ok("Asignación eliminada exitosamente"));
        }

        [HttpGet("subordinate-tree")]
        [Authorize(Policy = Permissions.Supervisores_Read)]
        public async Task<ActionResult<List<string>>> GetSubordinateTree(CancellationToken cancellationToken)
        {
            var ids = await _supervisorGestorService.GetAllSubordinateUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
            return Ok(ApiResponse<List<string>>.Ok(ids));
        }
    }
}
