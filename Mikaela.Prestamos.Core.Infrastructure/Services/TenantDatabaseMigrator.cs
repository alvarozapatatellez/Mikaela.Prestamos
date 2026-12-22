using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Services
{
    public interface ITenantDatabaseMigrator
    {
        /// <summary>Aplica las migraciones EF pendientes a una base dedicada de tenant. Idempotente.</summary>
        Task<bool> MigrarAsync(string connectionString, Guid tenantId, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Aplica las migraciones a las bases DEDICADAS de tenant.
    ///
    /// El pipeline de despliegue solo migra la base compartida/principal, y el provisioner
    /// solo migra cuando CREA la base dedicada: las bases de tenants que ya existían se
    /// quedaban atrás y cada migración nueva las rompía (columna inexistente) hasta que se
    /// aplicaba a mano. Este migrador se invoca desde TenantMiddleware una vez por tenant
    /// y por proceso: la primera request de cada instancia después de un despliegue asegura
    /// el esquema y el resto de requests no paga nada.
    /// </summary>
    public class TenantDatabaseMigrator : ITenantDatabaseMigrator
    {
        public async Task<bool> MigrarAsync(string connectionString, Guid tenantId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(connectionString) || tenantId == Guid.Empty)
                return false;

            // Misma configuración que CreateDedicatedContext del provisioner: sin esto el
            // historial de migraciones se buscaría en el esquema equivocado.
            var options = new DbContextOptionsBuilder<PrestamosDbContext>()
                .UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "prestamos");
                    npgsql.UseNetTopologySuite();
                })
                .UseSnakeCaseNamingConvention()
                .Options;

            var tenantContext = new TenantContext();
            tenantContext.SetTenantId(tenantId);

            await using var db = new PrestamosDbContext(options, tenantContext);
            await db.Database.MigrateAsync(cancellationToken);
            return true;
        }
    }
}
