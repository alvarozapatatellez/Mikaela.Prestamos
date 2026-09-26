using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Provisioning;

namespace Mikaela.Prestamos.Api.Controllers
{
    /// <summary>
    /// API interna machine-to-machine. La invoca Auth, no un usuario: la protege
    /// <c>InternalApiKeyMiddleware</c> (header X-Internal-Key). Queda fuera del Swagger
    /// publico porque maneja credenciales de base de datos.
    ///
    /// El servicio encriptado deltrial se queda en Auth; lo que se pide aqui es que
    /// Prestamos haga el trabajo con la base, que es donde estan el esquema y los datos.
    /// </summary>
    [ApiController]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route("api/internal/tenant-databases")]
    public class InternalTenantDatabasesController : ControllerBase
    {
        private readonly ITenantDatabaseProvisioner _provisioner;
        private readonly ILogger<InternalTenantDatabasesController> _logger;

        public InternalTenantDatabasesController(
            ITenantDatabaseProvisioner provisioner,
            ILogger<InternalTenantDatabasesController> logger)
        {
            _provisioner = provisioner;
            _logger = logger;
        }

        /// <summary>
        /// Crea la base dedicada del tenant y le copia sus datos. Es idempotente: si ya
        /// existia una base a medias de un intento fallido, la reutiliza y vuelve a copiar.
        /// Nunca devuelve 500 por un fallo de aprovisionamiento: el error va en el cuerpo
        /// con success=false para que Auth lo registre y lo muestre en el orquestador.
        /// </summary>
        [HttpPost("provision")]
        public async Task<IActionResult> Provision(
            [FromBody] TenantDatabaseProvisionRequest request,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Peticion de aprovisionamiento recibida para el tenant {TenantId} (base {Database})",
                request?.TenantId, request?.DatabaseName);

            if (request is null)
            {
                return BadRequest(new { success = false, error = "Cuerpo de la peticion vacio" });
            }

            var result = await _provisioner.ProvisionAsync(request, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Borra de la base compartida los datos del tenant ya respaldados en su base
        /// dedicada. Lo dispara Auth cuando se cumple el plazo de retencion configurado.
        /// </summary>
        [HttpPost("purge-trial-data")]
        public async Task<IActionResult> PurgeTrialData([FromQuery] Guid tenantId, CancellationToken cancellationToken)
        {
            if (tenantId == Guid.Empty)
            {
                return BadRequest(new { success = false, error = "tenantId es obligatorio" });
            }

            var result = await _provisioner.PurgeTrialDataAsync(tenantId, cancellationToken);
            return Ok(result);
        }
    }
}
