using Merakodesoft.Auth.ApiClient;
using Merakodesoft.Auth.Contracts.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.DTOs;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class RolesController : ControllerBase
    {
        private readonly IAuthApiClient _auth;

        public RolesController(IAuthApiClient auth)
        {
            _auth = auth;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken ct)
        {
            var result = await _auth.Roles.GetAllAsync(null, ct);
            return Ok(ApiResponse<List<RoleDto>>.Ok(result.Data.Items.ToList()));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var result = await _auth.Roles.GetByIdAsync(id, ct);
            if (result is null)
                return NotFound(ApiResponse.Failure("Rol no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<RoleDto>.Ok(result.Data));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateRoleRequest request, CancellationToken ct)
        {
            var result = await _auth.Roles.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Data.RoleId },
                ApiResponse<RoleDto>.Ok(result.Data, "Rol creado exitosamente"));
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateRoleRequest request, CancellationToken ct)
        {
            var result = await _auth.Roles.UpdateAsync(id, request, ct);
            if (result is null)
                return NotFound(ApiResponse.Failure("Rol no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<RoleDto>.Ok(result.Data, "Rol actualizado exitosamente"));
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            await _auth.Roles.DeleteAsync(id, ct);
            return Ok(ApiResponse.Ok("Rol desactivado exitosamente"));
        }

        [HttpPost("{id:guid}/permissions")]
        public async Task<IActionResult> AssignPermissions(Guid id, [FromBody] AssignPermissionsRequest request, CancellationToken ct)
        {
            await _auth.Roles.AssignPermissionsAsync(id, request.PermissionIds, ct);
            return Ok(ApiResponse.Ok("Permisos asignados exitosamente"));
        }
    }
}
