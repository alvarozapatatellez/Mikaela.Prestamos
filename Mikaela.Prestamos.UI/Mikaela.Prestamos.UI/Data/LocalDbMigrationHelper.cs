using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.UI.Data.Entities;

namespace Mikaela.Prestamos.UI.Data
{
    /// <summary>
    /// Aplica cambios de esquema en la base SQLite de forma idempotente, sin depender de
    /// migraciones de EF Core. Esto permite conservar los datos locales entre actualizaciones.
    /// </summary>
    public static class LocalDbMigrationHelper
    {
        private const string VersionKey = "DbSchemaVersion";

        public static async Task ApplyAsync(LocalDbContext db, ILogger? logger = null, CancellationToken ct = default)
        {
            var versionEntry = await db.Configs
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Key == VersionKey, ct);

            int version = 0;
            if (versionEntry is not null && int.TryParse(versionEntry.Value, out var v))
            {
                version = v;
            }

            if (version < 1)
            {
                // Fase 11.5: soporte para bienes de garantía y evidencia fotográfica offline.
                await RunSafeAsync(db, @"
                    ALTER TABLE SolicitudesCreditoLocal ADD COLUMN BienesGarantiaJson TEXT NULL;
                ", logger, ct);

                await RunSafeAsync(db, @"
                    ALTER TABLE SolicitudesCreditoLocal ADD COLUMN DocumentosJson TEXT NULL;
                ", logger, ct);

                version = 1;
            }

            if (version < 2)
            {
                // Datos de asalariado en la solicitud (empleo, salario y día de cobro).
                await RunSafeAsync(db, @"
                    ALTER TABLE SolicitudesCreditoLocal ADD COLUMN EsAsalariado INTEGER NOT NULL DEFAULT 0;
                ", logger, ct);

                await RunSafeAsync(db, @"
                    ALTER TABLE SolicitudesCreditoLocal ADD COLUMN Empleador TEXT NULL;
                ", logger, ct);

                await RunSafeAsync(db, @"
                    ALTER TABLE SolicitudesCreditoLocal ADD COLUMN Puesto TEXT NULL;
                ", logger, ct);

                await RunSafeAsync(db, @"
                    ALTER TABLE SolicitudesCreditoLocal ADD COLUMN AntiguedadEmpleoMeses INTEGER NULL;
                ", logger, ct);

                await RunSafeAsync(db, @"
                    ALTER TABLE SolicitudesCreditoLocal ADD COLUMN SalarioMensual REAL NULL;
                ", logger, ct);

                await RunSafeAsync(db, @"
                    ALTER TABLE SolicitudesCreditoLocal ADD COLUMN TelefonoEmpleo TEXT NULL;
                ", logger, ct);

                await RunSafeAsync(db, @"
                    ALTER TABLE SolicitudesCreditoLocal ADD COLUMN DiaCobro INTEGER NULL;
                ", logger, ct);

                version = 2;
            }

            if (version < 3)
            {
                // Fecha estimada del primer pago de la solicitud (plan de referencia).
                await RunSafeAsync(db, @"
                    ALTER TABLE SolicitudesCreditoLocal ADD COLUMN FechaInicioEstimada TEXT NULL;
                ", logger, ct);

                version = 3;
            }

            versionEntry = await db.Configs.FirstOrDefaultAsync(c => c.Key == VersionKey, ct);
            if (versionEntry is null)
            {
                db.Configs.Add(new ConfigLocal
                {
                    Key = VersionKey,
                    Value = version.ToString(),
                    Description = "Versión del esquema de la base local",
                    UpdatedAt = DateTime.UtcNow,
                });
            }
            else
            {
                versionEntry.Value = version.ToString();
                versionEntry.UpdatedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync(ct);
        }

        private static async Task RunSafeAsync(LocalDbContext db, string sql, ILogger? logger, CancellationToken ct)
        {
            try
            {
                await db.Database.ExecuteSqlRawAsync(sql, ct);
            }
            catch (Exception ex)
            {
                // SQLite falla si la columna ya existe; eso es esperado/idempotente.
                logger?.LogWarning(ex, "Migración local: posiblemente la columna ya existe. SQL: {Sql}", sql);
            }
        }
    }
}
