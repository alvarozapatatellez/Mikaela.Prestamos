using Merakodesoft.Auth.ApiClient;
using Merakodesoft.Auth.Contracts.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Api.Services;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Application.Services;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SupervisoresController : ControllerBase
    {
        private readonly ISupervisorService _supervisorService;
        private readonly IAuthApiClient _auth;
        private readonly ICurrentUserService _currentUser;
        private readonly ISubscriptionLimitService _limitService;

        private const string SupervisorRoleName = "Supervisor";

        public SupervisoresController(
            ISupervisorService supervisorService,
            IAuthApiClient auth,
            ICurrentUserService currentUser,
            ISubscriptionLimitService limitService)
        {
            _supervisorService = supervisorService;
            _auth = auth;
            _currentUser = currentUser;
            _limitService = limitService;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Supervisores_Read)]
        public async Task<ActionResult<List<SupervisorDto>>> GetAll(CancellationToken ct)
        {
            var items = await _supervisorService.GetAllAsync(ct);

            // Enrich with Auth user info
            var authUsersResult = await _auth.Users.GetAllAsync(null, ct);
            var authUsers = authUsersResult.Data.Items.ToDictionary(u => u.UserId.ToString(), u => u);

            foreach (var item in items)
            {
                if (authUsers.TryGetValue(item.AuthUserId, out var user))
                {
                    item.AuthUserName = user.UserName;
                    item.AuthUserEmail = user.Email;
                    item.AuthUserIsActive = user.IsActive;
                }
            }

            return Ok(ApiResponse<List<SupervisorDto>>.Ok(items));
        }

        [HttpGet("{id:guid}")]
        [Authorize(Policy = Permissions.Supervisores_Read)]
        public async Task<ActionResult<SupervisorDto>> GetById(Guid id, CancellationToken ct)
        {
            var item = await _supervisorService.GetByIdAsync(id, ct);
            if (item is null)
                return NotFound(ApiResponse.Failure("Supervisor no encontrado", HttpContext.TraceIdentifier));

            // Enrich with Auth user info
            if (Guid.TryParse(item.AuthUserId, out var authUserId))
            {
                try
                {
                    var user = await _auth.Users.GetByIdAsync(authUserId, ct);
                    item.AuthUserName = user.Data.UserName;
                    item.AuthUserEmail = user.Data.Email;
                    item.AuthUserIsActive = user.Data.IsActive;
                }
                catch
                {
                    // ignore enrichment errors
                }
            }

            return Ok(ApiResponse<SupervisorDto>.Ok(item));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Supervisores_Manage)]
        public async Task<ActionResult<SupervisorDto>> Create([FromBody] CreateSupervisorRequest request, CancellationToken ct)
        {
            if (!Guid.TryParse(request.AuthUserId, out var authUserId))
                return BadRequest(ApiResponse.Failure("AuthUserId no válido", HttpContext.TraceIdentifier));

            // Validar que el usuario exista en Auth y tenga rol Supervisor
            try
            {
                var authUser = await _auth.Users.GetByIdAsync(authUserId, ct);
                if (authUser.Data.Roles == null || !authUser.Data.Roles.Contains(SupervisorRoleName, StringComparer.OrdinalIgnoreCase))
                    return BadRequest(ApiResponse.Failure($"El usuario seleccionado no tiene el rol '{SupervisorRoleName}'", HttpContext.TraceIdentifier));
            }
            catch
            {
                return BadRequest(ApiResponse.Failure("El usuario de Auth no existe", HttpContext.TraceIdentifier));
            }

            var item = await _supervisorService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = item.Id }, ApiResponse<SupervisorDto>.Ok(item, "Supervisor creado exitosamente"));
        }

        [HttpPost("with-user")]
        [Authorize(Policy = Permissions.Supervisores_Manage)]
        public async Task<ActionResult<SupervisorDto>> CreateWithUser([FromBody] CreateSupervisorWithUserRequest request, CancellationToken ct)
        {
            // El limite de supervisores se cuenta sobre los supervisores existentes: antes se
            // pasaba un uso de -1, lo que hacia que la validacion siempre pasara.
            var maxSupervisors = await _limitService.GetLimitAsync("Prestamos.MaxSupervisors");
            if (maxSupervisors.HasValue)
            {
                var currentSupervisors = (await _supervisorService.GetAllAsync(ct)).Count;
                if (currentSupervisors + 1 > maxSupervisors.Value)
                    return BadRequest(ApiResponse.Failure($"Se ha alcanzado el limite maximo de supervisores ({maxSupervisors.Value})", HttpContext.TraceIdentifier));
            }

            // Normalizar: EmailUser es la parte local (sin @)
            var emailUser = request.Email.Split('@').FirstOrDefault() ?? request.Email;
            if (string.IsNullOrWhiteSpace(emailUser))
                return BadRequest(ApiResponse.Failure("El correo es requerido", HttpContext.TraceIdentifier));

            var domain = !string.IsNullOrWhiteSpace(_currentUser.EmailDomain) ? $"@{_currentUser.EmailDomain}" : "";
            var fullEmail = $"{emailUser}{domain}";

            var maxUsers = await _limitService.GetLimitAsync("Prestamos.MaxUsers");
            if (maxUsers.HasValue)
            {
                var allUsers = await _auth.Users.GetAllAsync(null, ct);
                var currentCount = allUsers.Data.Items.Count();
                if (currentCount >= maxUsers.Value)
                    return BadRequest(ApiResponse.Failure($"Se ha alcanzado el limite maximo de usuarios ({maxUsers.Value})", HttpContext.TraceIdentifier));
            }

            // Validar que el email completo no esté duplicado en Auth
            try
            {
                await _auth.Users.GetByEmailAsync(fullEmail, ct);
                return BadRequest(ApiResponse.Failure($"Ya existe un usuario con el email {fullEmail}", HttpContext.TraceIdentifier));
            }
            catch (Merakodesoft.Auth.ApiClient.Exceptions.ApiException ex) when (ex.StatusCode == StatusCodes.Status404NotFound)
            {
                // No existe, podemos continuar
            }

            var userResult = await _auth.Users.CreateAsync(new CreateUserRequest
            {
                EmailUser = emailUser,
                UserName = emailUser,
                Password = request.Password,
                FullName = request.NombreCompleto,
                PhoneNumber = request.Telefono,
            }, ct);

            var userId = userResult.Data.UserId;

            var supervisorRequest = new CreateSupervisorRequest
            {
                AuthUserId = userId.ToString(),
                NombreCompleto = request.NombreCompleto,
                Telefono = request.Telefono,
                Email = fullEmail,
            };
            var supervisor = await _supervisorService.CreateAsync(supervisorRequest, ct);

            var roleIds = request.RoleIds ?? new List<Guid>();
            // Asegurar que siempre tenga el rol Supervisor
            var supervisorRole = await GetSupervisorRoleIdAsync(ct);
            if (supervisorRole.HasValue && !roleIds.Contains(supervisorRole.Value))
                roleIds = roleIds.Concat(new[] { supervisorRole.Value }).ToList();

            if (roleIds.Any())
            {
                await _auth.Users.AssignRolesAsync(userId, roleIds, ct);
            }

            return CreatedAtAction(nameof(GetById), new { id = supervisor.Id }, ApiResponse<SupervisorDto>.Ok(supervisor, "Supervisor creado exitosamente"));
        }

        [HttpPut("{id:guid}")]
        [Authorize(Policy = Permissions.Supervisores_Manage)]
        public async Task<ActionResult<SupervisorDto>> Update(Guid id, [FromBody] UpdateSupervisorRequest request, CancellationToken ct)
        {
            var item = await _supervisorService.UpdateAsync(id, request, ct);
            if (item is null)
                return NotFound(ApiResponse.Failure("Supervisor no encontrado", HttpContext.TraceIdentifier));

            // Sincronizar Auth user
            if (Guid.TryParse(item.AuthUserId, out var authUserId))
            {
                try
                {
                    await _auth.Users.UpdateAsync(authUserId, new UpdateUserRequest
                    {
                        FullName = request.NombreCompleto,
                        PhoneNumber = request.Telefono,
                    }, ct);
                }
                catch
                {
                    // ignore sync errors
                }
            }

            return Ok(ApiResponse<SupervisorDto>.Ok(item, "Supervisor actualizado exitosamente"));
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Permissions.Supervisores_Manage)]
        public async Task<ActionResult> Delete(Guid id, CancellationToken ct)
        {
            var supervisor = await _supervisorService.GetByIdAsync(id, ct);
            if (supervisor is null)
                return NotFound(ApiResponse.Failure("Supervisor no encontrado", HttpContext.TraceIdentifier));

            var result = await _supervisorService.DeleteAsync(id, ct);
            if (!result)
                return NotFound(ApiResponse.Failure("Supervisor no encontrado", HttpContext.TraceIdentifier));

            // Desactivar el usuario de Auth vinculado
            if (Guid.TryParse(supervisor.AuthUserId, out var authUserId))
            {
                try
                {
                    await _auth.Users.DeleteAsync(authUserId, ct);
                }
                catch
                {
                    // Log but don't fail: el supervisor ya fue desactivado localmente
                }
            }

            return Ok(ApiResponse.Ok("Supervisor eliminado exitosamente"));
        }

        private async Task<Guid?> GetSupervisorRoleIdAsync(CancellationToken ct)
        {
            try
            {
                var rolesResult = await _auth.Roles.GetAllAsync(null, ct);
                var supervisorRole = rolesResult.Data.Items.FirstOrDefault(r => r.Name.Equals(SupervisorRoleName, StringComparison.OrdinalIgnoreCase));
                return supervisorRole?.RoleId;
            }
            catch
            {
                return null;
            }
        }
    }
}
