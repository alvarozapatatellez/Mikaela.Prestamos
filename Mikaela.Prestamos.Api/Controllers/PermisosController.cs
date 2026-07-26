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
    public class PermisosController : ControllerBase
    {
        private readonly IAuthApiClient _auth;

        public PermisosController(IAuthApiClient auth)
        {
            _auth = auth;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] Guid? tenantId, CancellationToken ct)
        {
            var query = new PagedFilterQuery { PageSize = PagedFilterQuery.MaxPageSize };
            if (tenantId.HasValue)
                query.TenantId = tenantId;
            var result = await _auth.Permissions.GetAllAsync(query, ct);
            return Ok(ApiResponse<List<PermissionDto>>.Ok(result.Data.Items.ToList()));
        }
    }
}
