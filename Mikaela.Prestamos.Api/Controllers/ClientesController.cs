using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Application.Services;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ClientesController : ControllerBase
    {
        private readonly IClienteService _clienteService;
        private readonly ISubscriptionLimitService _limitService;

        public ClientesController(IClienteService clienteService, ISubscriptionLimitService limitService)
        {
            _clienteService = clienteService;
            _limitService = limitService;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Clientes_Read)]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var clientes = await _clienteService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<List<ClienteDto>>.Ok(clientes));
        }

        /// <summary>
        /// Listado paginado y filtrado (búsqueda por nombre/documento/teléfono/correo,
        /// gestor y estado activo/inactivo). Es la variante que debe consumir la interfaz
        /// de listado; GetAll sin paginación se conserva para compatibilidad.
        /// </summary>
        [HttpGet("paged")]
        [Authorize(Policy = Permissions.Clientes_Read)]
        public async Task<IActionResult> GetAllPaged(
            [FromQuery] string? buscar,
            [FromQuery] Guid? gestorId,
            [FromQuery] bool? activos,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var filtros = new ClienteFiltrosDto
            {
                Buscar = buscar,
                GestorId = gestorId,
                Activos = activos,
                Pagina = page,
                TamanoPagina = pageSize,
            };

            var resultado = await _clienteService.GetAllPagedAsync(filtros, cancellationToken);
            return Ok(ApiResponse<ClienteListPagedDto>.Ok(resultado));
        }

        /// <summary>
        /// Sección de recuperación de cartera: clientes inactivos paginados con su saldo
        /// agregado. conSaldo=true solo los que tienen cartera por cobrar; false los
        /// liquidados; null todos.
        /// </summary>
        [HttpGet("recuperar-cartera")]
        [Authorize(Policy = Permissions.Clientes_Read)]
        public async Task<IActionResult> GetRecuperacionCartera(
            [FromQuery] string? buscar,
            [FromQuery] Guid? gestorId,
            [FromQuery] bool? conSaldo,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var resultado = await _clienteService.GetRecuperacionCarteraAsync(buscar, gestorId, conSaldo, page, pageSize, cancellationToken);
            return Ok(ApiResponse<ClienteRecuperacionPagedDto>.Ok(resultado));
        }

        /// <summary>Reactiva un cliente inactivo: vuelve a estar disponible para préstamos y listados.</summary>
        [HttpPost("{id:guid}/reactivar")]
        [Authorize(Policy = Permissions.Clientes_Update)]
        public async Task<IActionResult> Reactivar(Guid id, CancellationToken cancellationToken)
        {
            var reactivado = await _clienteService.ReactivarAsync(id, cancellationToken);
            if (!reactivado)
                return NotFound(ApiResponse.Failure("Cliente no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse.Ok("Cliente reactivado exitosamente"));
        }

        [HttpGet("{id:guid}")]
        [Authorize(Policy = Permissions.Clientes_Read)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)        {
            var cliente = await _clienteService.GetByIdAsync(id, cancellationToken);
            if (cliente is null)
                return NotFound(ApiResponse.Failure("Cliente no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<ClienteDto>.Ok(cliente));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Clientes_Create)]
        public async Task<IActionResult> Create([FromBody] CreateClienteRequest request, CancellationToken cancellationToken)
        {
            try
            {
                // Límite del plan: clientes registrados del tenant (ausente = sin límite).
                var maxClientes = await _limitService.GetLimitAsync("Prestamos.ClientManagement");
                if (maxClientes.HasValue)
                {
                    var clientes = await _clienteService.GetAllAsync(cancellationToken);
                    if (clientes.Count >= maxClientes.Value)
                        return BadRequest(ApiResponse.Failure($"El plan actual permite hasta {maxClientes.Value} clientes. Actualiza el plan para registrar más.", HttpContext.TraceIdentifier));
                }

                var cliente = await _clienteService.CreateAsync(request, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = cliente.Id },
                    ApiResponse<ClienteDto>.Ok(cliente, "Cliente creado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                var existing = await _clienteService.FindByDocumentoAsync(
                    request.TipoDocumentoId, request.NumeroDocumento, cancellationToken);
                return Conflict(new ApiResponse<ClienteDto>
                {
                    Success = false,
                    Error = ex.Message,
                    Data = existing
                });
            }
        }

        [HttpPut("{id:guid}")]
        [Authorize(Policy = Permissions.Clientes_Update)]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateClienteRequest request, CancellationToken cancellationToken)
        {
            var cliente = await _clienteService.UpdateAsync(id, request, cancellationToken);
            if (cliente is null)
                return NotFound(ApiResponse.Failure("Cliente no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<ClienteDto>.Ok(cliente, "Cliente actualizado exitosamente"));
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Permissions.Clientes_Delete)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            var deleted = await _clienteService.DeleteAsync(id, cancellationToken);
            if (!deleted)
                return NotFound(ApiResponse.Failure("Cliente no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse.Ok("Cliente desactivado exitosamente"));
        }

        [HttpPost("{id:guid}/assign")]
        [Authorize(Policy = Permissions.Clientes_Assign)]
        public async Task<IActionResult> AssignGestor(Guid id, [FromBody] AssignGestorRequest request, CancellationToken cancellationToken)
        {
            var cliente = await _clienteService.AssignGestorAsync(id, request.GestorId, cancellationToken);
            if (cliente is null)
                return NotFound(ApiResponse.Failure("Cliente no encontrado", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<bool>.Ok(true, "Gestor asignado exitosamente"));
        }
    }
}
