using Mikaela.Prestamos.Core.Infrastructure.Provisioning;

namespace Mikaela.Prestamos.Core.Infrastructure.Interfaces
{
    /// <summary>
    /// Aprovisiona la BD dedicada de un tenant: crea la base y su rol, aplica el esquema,
    /// siembra los catalogos globales y le copia los datos del tenant con las mismas
    /// claves primarias. Es idempotente para poder reintentar una provision fallida.
    /// </summary>
    public interface ITenantDatabaseProvisioner
    {
        Task<TenantDatabaseProvisionResult> ProvisionAsync(
            TenantDatabaseProvisionRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Borra de la base compartida los datos del tenant (el respaldo del trial).
        /// Solo toca filas con tenant_id: los catalogos globales se quedan.
        /// </summary>
        Task<TrialDataPurgeResult> PurgeTrialDataAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default);
    }
}
