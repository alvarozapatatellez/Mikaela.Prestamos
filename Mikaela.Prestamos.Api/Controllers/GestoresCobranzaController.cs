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
    public class GestoresCobranzaController : ControllerBase
    {
        private readonly IGestorCobranzaService _gestorService;
        private readonly IAuthApiClient _auth;
        private readonly ICurrentUserService _currentUser;
        private readonly ISubscriptionLimitService _limitService;

        public GestoresCobranzaController(
            IGestorCobranzaService gestorService,
            IAuthApiClient auth,
            ICurrentUserService currentUser,
            ISubscriptionLimitService limitService)
        {
            _gestorService = gestorService;
            _auth = auth;
            _currentUser = currentUser;
            _limitService = limitService;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Gestores_Read)]
        public async Task<ActionResult<List<GestorCobranzaDto>>> GetAll(CancellationToken ct)
        {
            var items = await _gestorService.GetAllAsync(ct);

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

            return Ok(ApiResponse<List<GestorCobranzaDto>>.Ok(items));
        }

        [HttpGet("{id:guid}")]
        [Authorize(Policy = Permissions.Gestores_Read)]
        public async Task<ActionResult<GestorCobranzaDto>> GetById(Guid id, CancellationToken ct)
        {
            var item = await _gestorService.GetByIdAsync(id, ct);
            if (item is null)
                return NotFound(ApiResponse.Failure("Gestor no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<GestorCobranzaDto>.Ok(item));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Gestores_Manage)]
        public async Task<ActionResult<GestorCobranzaDto>> Create([FromBody] CreateGestorCobranzaRequest request, CancellationToken ct)
        {
            if (!Guid.TryParse(request.AuthUserId, out var authUserId))
                return BadRequest(ApiResponse.Failure("AuthUserId no válido", HttpContext.TraceIdentifier));

            // Validar que el usuario exista en Auth
            try
            {
                await _auth.Users.GetByIdAsync(authUserId, ct);
            }
            catch
            {
                return BadRequest(ApiResponse.Failure("El usuario de Auth no existe", HttpContext.TraceIdentifier));
            }

            var item = await _gestorService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = item.Id }, ApiResponse<GestorCobranzaDto>.Ok(item, "Gestor creado exitosamente"));
        }

        [HttpPost("with-user")]
        [Authorize(Policy = Permissions.Gestores_Manage)]
        public async Task<ActionResult<GestorCobranzaDto>> CreateWithUser([FromBody] CreateGestorWithUserRequest request, CancellationToken ct)
        {
            // El limite de gestores se cuenta sobre los gestores existentes: antes se pasaba un
            // uso de -1, lo que hacia que la validacion siempre pasara.
            var maxGestores = await _limitService.GetLimitAsync("Prestamos.MaxGestores");
            if (maxGestores.HasValue)
            {
                var currentGestores = (await _gestorService.GetAllAsync(ct)).Count;
                if (currentGestores + 1 > maxGestores.Value)
                    return BadRequest(ApiResponse.Failure($"Se ha alcanzado el limite maximo de gestores ({maxGestores.Value})", HttpContext.TraceIdentifier));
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
                UserName = request.UserName,
                Password = request.Password,
                FullName = request.NombreCompleto,
                PhoneNumber = request.Telefono,
            }, ct);

            var userId = userResult.Data.UserId;

            var gestorRequest = new CreateGestorCobranzaRequest
            {
                AuthUserId = userId.ToString(),
                NombreCompleto = request.NombreCompleto,
                Telefono = request.Telefono,
                Email = fullEmail,
            };
            var gestor = await _gestorService.CreateAsync(gestorRequest, ct);

            if (request.RoleIds?.Any() == true)
            {
                await _auth.Users.AssignRolesAsync(userId, request.RoleIds, ct);
            }

            return CreatedAtAction(nameof(GetById), new { id = gestor.Id }, ApiResponse<GestorCobranzaDto>.Ok(gestor, "Gestor creado exitosamente"));
        }

        [HttpPut("{id:guid}")]
        [Authorize(Policy = Permissions.Gestores_Manage)]
        public async Task<ActionResult<GestorCobranzaDto>> Update(Guid id, [FromBody] UpdateGestorCobranzaRequest request, CancellationToken ct)
        {
            // Si se vincula un usuario de Auth a un gestor sin usuario, validar que exista
            if (!string.IsNullOrWhiteSpace(request.AuthUserId))
            {
                if (!Guid.TryParse(request.AuthUserId, out var authUserId))
                    return BadRequest(ApiResponse.Failure("AuthUserId no válido", HttpContext.TraceIdentifier));

                try
                {
                    await _auth.Users.GetByIdAsync(authUserId, ct);
                }
                catch
                {
                    return BadRequest(ApiResponse.Failure("El usuario de Auth no existe", HttpContext.TraceIdentifier));
                }
            }

            var item = await _gestorService.UpdateAsync(id, request, ct);
            if (item is null)
                return NotFound(ApiResponse.Failure("Gestor no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<GestorCobranzaDto>.Ok(item, "Gestor actualizado exitosamente"));
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Permissions.Gestores_Manage)]
        public async Task<ActionResult> Delete(Guid id, CancellationToken ct)
        {
            var gestor = await _gestorService.GetByIdAsync(id, ct);
            if (gestor is null)
                return NotFound(ApiResponse.Failure("Gestor no encontrado", HttpContext.TraceIdentifier));

            var result = await _gestorService.DeleteAsync(id, ct);
            if (!result)
                return NotFound(ApiResponse.Failure("Gestor no encontrado", HttpContext.TraceIdentifier));

            // Desactivar el usuario de Auth vinculado
            if (Guid.TryParse(gestor.AuthUserId, out var authUserId))
            {
                try
                {
                    await _auth.Users.DeleteAsync(authUserId, ct);
                }
                catch
                {
                    // Log but don't fail: el gestor ya fue desactivado localmente
                }
            }

            return Ok(ApiResponse.Ok("Gestor eliminado exitosamente"));
        }
    }
}
