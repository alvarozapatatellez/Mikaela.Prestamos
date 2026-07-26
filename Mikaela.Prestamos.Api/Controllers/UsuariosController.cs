using Merakodesoft.Auth.ApiClient;
using Merakodesoft.Auth.Contracts.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UsuariosController : ControllerBase
    {
        private readonly IAuthApiClient _auth;
        private readonly ISubscriptionLimitService _limitService;

        public UsuariosController(IAuthApiClient auth, ISubscriptionLimitService limitService)
        {
            _auth = auth;
            _limitService = limitService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken ct)
        {
            var result = await _auth.Users.GetAllAsync(null, ct);
            return Ok(ApiResponse<List<UserDto>>.Ok(result.Data.Items.ToList()));
        }

        [HttpGet("by-role")]
        public async Task<IActionResult> GetByRoleName([FromQuery] string roleName, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(roleName))
                return BadRequest(ApiResponse.Failure("El nombre del rol es requerido", HttpContext.TraceIdentifier));

            var result = await _auth.Users.GetByRoleNameAsync(roleName, ct);
            return Ok(ApiResponse<List<UserDto>>.Ok(result.Data.ToList()));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var result = await _auth.Users.GetByIdAsync(id, ct);
            if (result is null)
                return NotFound(ApiResponse.Failure("Usuario no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<UserDto>.Ok(result.Data));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken ct)
        {
            var maxUsers = await _limitService.GetLimitAsync("Prestamos.MaxUsers");
            if (maxUsers.HasValue)
            {
                var allUsers = await _auth.Users.GetAllAsync(null, ct);
                var currentCount = allUsers.Data.Items.Count();
                if (currentCount >= maxUsers.Value)
                    return BadRequest(ApiResponse.Failure($"Se ha alcanzado el límite máximo de usuarios ({maxUsers.Value})", HttpContext.TraceIdentifier));
            }

            var result = await _auth.Users.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Data.UserId },
                ApiResponse<UserDto>.Ok(result.Data, "Usuario creado exitosamente"));
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken ct)
        {
            var result = await _auth.Users.UpdateAsync(id, request, ct);
            if (result is null)
                return NotFound(ApiResponse.Failure("Usuario no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<UserDto>.Ok(result.Data, "Usuario actualizado exitosamente"));
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            await _auth.Users.DeleteAsync(id, ct);
            return Ok(ApiResponse.Ok("Usuario desactivado exitosamente"));
        }

        [HttpPost("{id:guid}/roles")]
        public async Task<IActionResult> AssignRoles(Guid id, [FromBody] AssignRolesRequest request, CancellationToken ct)
        {
            await _auth.Users.AssignRolesAsync(id, request.RoleIds, ct);
            return Ok(ApiResponse.Ok("Roles asignados exitosamente"));
        }

        [HttpPost("{id:guid}/change-password")]
        public async Task<IActionResult> ChangePassword(Guid id, [FromBody] ChangePasswordRequest request, CancellationToken ct)
        {
            await _auth.Users.ChangePasswordAsync(id, request, ct);
            return Ok(ApiResponse.Ok("Contraseña actualizada exitosamente"));
        }
    }
}
