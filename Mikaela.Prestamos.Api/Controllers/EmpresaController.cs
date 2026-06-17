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
    public class EmpresaController : ControllerBase
    {
        private readonly IAuthApiClient _auth;

        public EmpresaController(IAuthApiClient auth)
        {
            _auth = auth;
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var result = await _auth.Tenants.GetByIdAsync(id, ct);
            if (result is null)
                return NotFound(ApiResponse.Failure("Empresa no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<TenantDto>.Ok(result.Data));
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTenantRequest request, CancellationToken ct)
        {
            var result = await _auth.Tenants.UpdateAsync(id, request, ct);
            if (result is null)
                return NotFound(ApiResponse.Failure("Empresa no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<TenantDto>.Ok(result.Data, "Empresa actualizada exitosamente"));
        }
    }
}
