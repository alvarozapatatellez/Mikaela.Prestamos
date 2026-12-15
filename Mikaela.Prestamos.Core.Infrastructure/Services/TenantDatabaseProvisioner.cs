using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Options;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Provisioning;
using Npgsql;

namespace Mikaela.Prestamos.Core.Infrastructure.Services
{
    /// <summary>
    /// Crea la BD dedicada de un tenant y le copia sus datos.
    ///
    /// Pasos: rol -> base -> postgis -> migraciones -> catalogos globales -> copia de las
    /// filas del tenant -> verificacion de conteos. Si algo falla devuelve el error en el
    /// resultado (nunca lo lanza hacia el pipeline) y deja la base a medio construir, que es
    /// inocua: el tenant sigue en la base compartida hasta que Auth marque la fila como Active.
    ///
    /// Todo es idempotente para que el boton de reintentar del orquestador sirva: la base y
    /// el rol existentes se reutilizan, y antes de copiar se borra cualquier copia parcial
    /// de un intento anterior.
    ///
    /// Lo que NO se copia son los catalogos globales: la base nueva se siembra sola con
    /// InitializeGlobalCatalogs, igual que la base compartida.
    /// </summary>
    public class TenantDatabaseProvisioner : ITenantDatabaseProvisioner
    {
        private const string TenantIdProperty = "TenantId";
        private const string ProductoPrestamos = "prestamos";
        private const int TimeoutPorDefectoMinutos = 30;

        /// <summary>
        /// TenantId de los catalogos globales (monedas, entidades_consecutivo). Viven
        /// con Guid.Empty porque DbInitializer los siembra sin asignarles tenant.
        /// </summary>
        private static readonly Guid TenantIdGlobal = Guid.Empty;

        private static readonly Regex IdentificadorValido =
            new("^[a-z][a-z0-9_]{2,62}$", RegexOptions.Compiled);

        private readonly PrestamosDbContext _sharedDbContext;
        private readonly ITenantConnectionResolver _connectionResolver;
        private readonly SharedDatabaseOptions _sharedOptions;
        private readonly ILogger<TenantDatabaseProvisioner> _logger;

        public TenantDatabaseProvisioner(
            PrestamosDbContext sharedDbContext,
            ITenantConnectionResolver connectionResolver,
            SharedDatabaseOptions sharedOptions,
            ILogger<TenantDatabaseProvisioner> logger)
        {
            _sharedDbContext = sharedDbContext;
            _connectionResolver = connectionResolver;
            _sharedOptions = sharedOptions;
            _logger = logger;
        }

        public async Task<TenantDatabaseProvisionResult> ProvisionAsync(
            TenantDatabaseProvisionRequest request,
            CancellationToken cancellationToken = default)
        {
            var stopwatch = Stopwatch.StartNew();
            var result = new TenantDatabaseProvisionResult();

            try
            {
                Validar(request);

                var timeout = request.TimeoutMinutes > 0 ? request.TimeoutMinutes : TimeoutPorDefectoMinutos;
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromMinutes(timeout));
                var ct = cts.Token;

                var connectionDedicada = $"Host={request.Host};Port={request.Port};Database={request.DatabaseName};Username={request.Username};Password={request.Password}";
                var connectionAdmin = ResolverConnectionStringAdmin();

                // 1. Rol, base y postgis (idempotentes). CREATE DATABASE no se puede
                //    ejecutar desde la base que se va a crear, de ahi la conexion admin.
                await using (var admin = new NpgsqlConnection(connectionAdmin))
                {
                    await admin.OpenAsync(ct);

                    await EnsureRoleAsync(admin, request.Username, request.Password, ct);
                    result.DatabaseCreated = await EnsureDatabaseAsync(admin, request.DatabaseName, request.Username, ct);
                    await EnsurePostgisAsync(admin, request.DatabaseName, ct);
                }

                // 2. Esquema en la base nueva.
                await using (var dedicated = CreateDedicatedContext(connectionDedicada, request.TenantId))
                {
                    // Ensure prestamos schema exists with correct owner and permissions
                    // This must happen BEFORE migrations run, as migrations create tables in this schema.
                    await dedicated.Database.ExecuteSqlRawAsync(
                        @"
                        DO $$
                        BEGIN
                            -- Create schema if it doesn't exist, with correct owner
                            IF NOT EXISTS (SELECT 1 FROM information_schema.schemata WHERE schema_name = 'prestamos') THEN
                                EXECUTE 'CREATE SCHEMA prestamos AUTHORIZATION ' || quote_ident(@owner);
                            ELSE
                                -- Schema exists, ensure correct owner
                                EXECUTE 'ALTER SCHEMA prestamos OWNER TO ' || quote_ident(@owner);
                            END IF;
                            
                            -- Grant all permissions on schema to owner
                            EXECUTE 'GRANT ALL ON SCHEMA prestamos TO ' || quote_ident(@owner);
                        END $$;",
                        new NpgsqlParameter("@owner", request.Username), ct);

                    await dedicated.Database.MigrateAsync(ct);
                    result.SchemaMigrated = true;

                    // 3. Se quitan TODAS las claves foraneas de la base nueva antes de copiar y se
                    //    devuelven al final. El grafo tiene ciclos (agendas_gestion se
                    //    referencia con registros_gestion, pagos con agendas_gestion), asi que
                    //    no existe ningun orden de copia que los resuelva: cada orden deja
                    //    alguna tabla insertando filas que apuntan a filas que todavia no
                    //    existen. Sin FKs el orden deja de importar y, al devolverlas,
                    //    Postgres valida TODO el grafo de una sola vez: si falta algo, el
                    //    nombre de la constraint en el error es el problema real.
                    var fks = await LeerFksAsync(_sharedDbContext, ct);
                    foreach (var fk in fks)
                    {
                        await dedicated.Database.ExecuteSqlRawAsync(
                            $"ALTER TABLE {fk.Tabla} DROP CONSTRAINT IF EXISTS {fk.Nombre}", ct);
                    }

                    var tablas = GetTablasACopiar();
                    _logger.LogInformation(
                        "Aprovisionando la base {Database} para el tenant {TenantId}: {Tablas} tablas ({TenantConTenant} con tenant, {Catalogos} catalogos globales, {Hijas} hijas de tenant) y {Fks} claves foraneas",
                        request.DatabaseName, request.TenantId, tablas.Count,
                        tablas.Count(t => t.Clase == ClaseDeTabla.ConTenant),
                        tablas.Count(t => t.Clase == ClaseDeTabla.CatalogoGlobal),
                        tablas.Count(t => t.Clase == ClaseDeTabla.HijaDeTenant),
                        fks.Count);

                    // La base dedicada es de un solo tenant: para reintentar se limpia
                    // entera. Sin FKs no hace falta ningun orden ni filtro de borrado.
                    foreach (var tabla in tablas)
                    {
                        await InvokeBorrarTodoAsync(dedicated, tabla.EntityType.ClrType, ct);
                    }

                    foreach (var tabla in tablas)
                    {
                        var table = GetTableName(tabla.EntityType);
                        var copy = tabla.Clase switch
                        {
                            ClaseDeTabla.CatalogoGlobal => await InvokeCopiarTablaAsync(
                                _sharedDbContext, dedicated, tabla.EntityType.ClrType, request.TenantId,
                                table, copiarTodo: true, ct),
                            ClaseDeTabla.HijaDeTenant => await InvokeCopiarTablaHijaAsync(
                                _sharedDbContext, dedicated, tabla, request.TenantId, table, ct),
                            _ => await InvokeCopiarTablaAsync(
                                _sharedDbContext, dedicated, tabla.EntityType.ClrType, request.TenantId,
                                table, copiarTodo: false, ct),
                        };

                        if (copy.DestinationRows > 0)
                        {
                            result.TablesWithData++;
                            result.TotalRowsCopied += copy.DestinationRows;
                        }

                        result.SourceTotalAfterCopy += copy.SourceRowsAfterCopy;
                        result.Tables[table] = copy;
                    }

                    // Los catalogos globales llegan copiados desde la base compartida (con
                    // sus ids de origen, que es lo que necesitan las claves foraneas de las
                    // filas copiadas). Este seed queda solo como red de seguridad: si la base
                    // compartida no traia alguno, lo crea aqui. Corre DESPUES de la copia a
                    // proposito: antes sembraria los suyos con GUIDs distintos.
                    DbInitializer.InitializeGlobalCatalogs(dedicated);
                    result.CatalogsSeeded = true;

                    // 4. Se devuelven las claves foraneas. Este es el paso que valida el
                    //    grafo completo de una vez: si alguna fila copiada apunta a una fila
                    //    que no se copio, falla aqui con el nombre de la constraint.
                    foreach (var fk in fks)
                    {
                        await dedicated.Database.ExecuteSqlRawAsync(
                            $"ALTER TABLE {fk.Tabla} ADD CONSTRAINT {fk.Nombre} {fk.Definicion}", ct);
                    }

                    // 5. Verificacion: cada tabla debe tener en la base nueva exactamente
                    //    las mismas filas que se copiaron.
                    var fallidas = result.Tables.Values.Where(t => !t.Verified).ToList();
                    if (fallidas.Count > 0)
                    {
                        var detalle = string.Join(", ", fallidas.Select(t => $"{t.Table} (origen {t.SourceRows}, destino {t.DestinationRows})"));
                        throw new InvalidOperationException($"La verificacion de conteos fallo en: {detalle}");
                    }
                }

                // 5. La base nueva ya es la buena: se invalida la resolucion para que el
                //    proximo request del tenant ya use la base dedicada.
                _connectionResolver.Invalidate();

                result.Success = true;
                _logger.LogInformation(
                    "Base {Database} aprovisionada para el tenant {TenantId}: {Tablas} tablas, {Filas} filas, en {Tiempo}",
                    request.DatabaseName, request.TenantId, result.TablesWithData, result.TotalRowsCopied, stopwatch.Elapsed);

                if (result.SourceTotalAfterCopy > result.TotalRowsCopied)
                {
                    _logger.LogWarning(
                        "El tenant {TenantId} escribio durante la copia: se movieron {Copiadas} filas y despues tenia {Actuales} en la base compartida",
                        request.TenantId, result.TotalRowsCopied, result.SourceTotalAfterCopy);
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                result.Error = "La aprovisionacion supero el tiempo maximo configurado. Se puede reintentar.";
                _logger.LogError(
                    "Se agoto el tiempo de aprovisionamiento de la base {Database} para el tenant {TenantId} (tope: {Minutos} min)",
                    request.DatabaseName, request.TenantId, request.TimeoutMinutes);
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
                _logger.LogError(ex, "Fallo la aprovisionacion de la base {Database} para el tenant {TenantId}", request.DatabaseName, request.TenantId);
            }
            finally
            {
                result.Duration = stopwatch.Elapsed;
            }

            return result;
        }

        public async Task<TrialDataPurgeResult> PurgeTrialDataAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default)
        {
            var stopwatch = Stopwatch.StartNew();
            var result = new TrialDataPurgeResult();

            try
            {
                if (tenantId == Guid.Empty)
                    throw new ArgumentException("tenantId es obligatorio");

                var plan = TopologicalOrder(GetTablasACopiar());

                // 1. Los ciclos (agendas_gestion <-> registros_gestion <-> pagos) no tienen
                //    orden de borrado posible: con las claves foraneas vivas, borrar una
                //    tabla primero choca con las filas de la otra que todavia la referencian.
                //    Sus FKs al ciclo son nullable, asi que se anulan antes de borrar nada.
                foreach (var tabla in plan.GrupoCiclo)
                {
                    await AnularFksDeCicloDeAsync(_sharedDbContext, tabla, plan.GrupoCiclo, tenantId, cancellationToken);
                }

                // 2. Las hijas de tenant (bienes_garantia) van antes que los padres: su FK
                //    suele estar en Restrict y bloquearia el borrado del padre.
                foreach (var tabla in plan.Orden.Where(t => t.Clase == ClaseDeTabla.HijaDeTenant))
                {
                    var table = GetTableName(tabla.EntityType);
                    var idsPadre = await InvokeLeerIdsAsync(_sharedDbContext, tabla.PadreDeTenant!.ClrType, tenantId);
                    var borradas = await InvokeBorrarTablaHijaAsync(
                        _sharedDbContext, tabla.EntityType.ClrType, idsPadre, tabla.FkAlPadre!, cancellationToken);

                    if (borradas > 0)
                    {
                        result.Tables[table] = borradas;
                        result.TotalRowsDeleted += borradas;
                    }
                }

                // 3. Las tablas con tenant al reves: primero las hijas, para no chocar con
                //    las claves foraneas (varias estan en Restrict). A diferencia de la
                //    copia, aqui las claves foraneas siguen vivas y en la base conviven
                //    otros tenants, asi que el orden importa y el filtro es obligatorio.
                //    Los catalogos globales no son del tenant y no se tocan.
                foreach (var tabla in plan.Orden.Where(t => t.Clase == ClaseDeTabla.ConTenant).Reverse())
                {
                    var table = GetTableName(tabla.EntityType);
                    var borradas = await InvokeBorrarTablaAsync(
                        _sharedDbContext, tabla.EntityType.ClrType, tenantId, cancellationToken);

                    if (borradas > 0)
                    {
                        result.Tables[table] = borradas;
                        result.TotalRowsDeleted += borradas;
                    }
                }

                result.Success = true;
                _logger.LogInformation(
                    "Datos del trial del tenant {TenantId} purgados de la base compartida: {Filas} filas en {Tablas} tablas",
                    tenantId, result.TotalRowsDeleted, result.Tables.Count);
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
                _logger.LogError(ex, "Fallo la purga de los datos del tenant {TenantId} en la base compartida", tenantId);
            }
            finally
            {
                result.Duration = stopwatch.Elapsed;
            }

            return result;
        }

        // --- Conexiones y contextos ---

        /// <summary>
        /// Conexion admin para crear roles y bases. Por defecto es la de la base compartida;
        /// si ese usuario no tiene CREATEDB se puede indicar otra con
        /// PROVISIONING_ADMIN_CONNECTION.
        /// </summary>
        private string ResolverConnectionStringAdmin()
        {
            var admin = Environment.GetEnvironmentVariable("PROVISIONING_ADMIN_CONNECTION");
            return string.IsNullOrWhiteSpace(admin) ? _sharedOptions.ConnectionString : admin;
        }

        private PrestamosDbContext CreateDedicatedContext(string connectionString, Guid tenantId)
        {
            var options = new DbContextOptionsBuilder<PrestamosDbContext>()
                .UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "prestamos");
                    npgsql.UseNetTopologySuite();
                })
                .UseSnakeCaseNamingConvention()
                .Options;

            // Contexto propio y descartable: el de la request sigue en la base compartida,
            // que es de donde se lee.
            var tenantContext = new TenantContext();
            tenantContext.SetTenantId(tenantId);

            return new PrestamosDbContext(options, tenantContext);
        }

        // --- DDL ---

        private static async Task EnsureRoleAsync(NpgsqlConnection admin, string role, string password, CancellationToken ct)
        {
            // El escapado lo hace postgres con format(): %I cita el identificador y %L el
            // literal, asi que ni el rol ni la clave se concatenan en el DDL.
            const string BuildDdl = @"
SELECT CASE WHEN EXISTS (SELECT 1 FROM pg_roles WHERE rolname = @role)
            THEN format('ALTER ROLE %I WITH LOGIN PASSWORD %L', @role, @password)
            ELSE format('CREATE ROLE %I WITH LOGIN PASSWORD %L', @role, @password)
       END";

            await using var build = new NpgsqlCommand(BuildDdl, admin);
            build.Parameters.AddWithValue("role", role);
            build.Parameters.AddWithValue("password", password);

            var ddl = (string?)await build.ExecuteScalarAsync(ct);
            if (string.IsNullOrWhiteSpace(ddl))
            {
                throw new InvalidOperationException("No se pudo construir la sentencia del rol dedicado");
            }

            await using var execute = new NpgsqlCommand(ddl, admin);
            await execute.ExecuteNonQueryAsync(ct);
        }

        private static async Task<bool> EnsureDatabaseAsync(NpgsqlConnection admin, string database, string owner, CancellationToken ct)
        {
            await using var info = new NpgsqlCommand(
                "SELECT pg_get_userbyid(datdba) FROM pg_database WHERE datname = @name", admin);
            info.Parameters.AddWithValue("name", database);
            var duenoActual = (string?)await info.ExecuteScalarAsync(ct);

            // template_postgis: la imagen Docker de PostGIS ya lo trae con la
            // extension instalada. Asi las BDs dedicadas heredan postgis sin
            // necesitar permisos de superuser para CREATE EXTENSION.
            // Si el template no existe, el error de PostgreSQL es claro.
            var sql = duenoActual == null
                ? "SELECT format('CREATE DATABASE %I OWNER %I ENCODING ''UTF8'' TEMPLATE template_postgis', @database, @owner)"
                // La base venia de un intento anterior con otro dueno: se corrige.
                : duenoActual == owner ? null : "SELECT format('ALTER DATABASE %I OWNER TO %I', @database, @owner)";

            if (sql is null)
            {
                return false;
            }

            await using var build = new NpgsqlCommand(sql, admin);
            build.Parameters.AddWithValue("database", database);
            build.Parameters.AddWithValue("owner", owner);

            var ddl = (string?)await build.ExecuteScalarAsync(ct);
            if (string.IsNullOrWhiteSpace(ddl))
            {
                throw new InvalidOperationException($"No se pudo construir la sentencia para la base '{database}'");
            }

            await using var execute = new NpgsqlCommand(ddl, admin);
            await execute.ExecuteNonQueryAsync(ct);

            // Grant CREATE on public schema to the owner so they can create schemas (e.g. 'prestamos')
            // during migrations. Without this, non-superuser owners get "permission denied for schema".
            await using var grant = new NpgsqlCommand(
                "GRANT CREATE ON SCHEMA public TO @owner", admin);
            grant.Parameters.AddWithValue("owner", owner);
            await grant.ExecuteNonQueryAsync(ct);

            // Also grant CREATE on 'prestamos' schema if it exists (for existing DBs that failed before this fix)
            // Use separate command to avoid DO block issues
            await using var checkSchema = new NpgsqlCommand(
                "SELECT 1 FROM information_schema.schemata WHERE schema_name = 'prestamos'", admin);
            var schemaExists = await checkSchema.ExecuteScalarAsync(ct);
            if (schemaExists != null)
            {
                await using var grantPrestamos = new NpgsqlCommand(
                    "GRANT CREATE ON SCHEMA prestamos TO @owner", admin);
                grantPrestamos.Parameters.AddWithValue("owner", owner);
                await grantPrestamos.ExecuteNonQueryAsync(ct);
            }

            return duenoActual == null;
        }

        /// <summary>
        /// Las columnas de ubicacion (geometry) del esquema exigen que postgis este
        /// instalado en la base. Sin esto, la migracion falla al crear esas columnas.
        /// </summary>
        private async Task EnsurePostgisAsync(NpgsqlConnection admin, string database, CancellationToken ct)
        {
            var builder = new NpgsqlConnectionStringBuilder(admin.ConnectionString) { Database = database };

            try
            {
                await using var postgis = new NpgsqlConnection(builder.ConnectionString);
                await postgis.OpenAsync(ct);
                await using var command = new NpgsqlCommand("CREATE EXTENSION IF NOT EXISTS postgis", postgis);
                await command.ExecuteNonQueryAsync(ct);
            }
            catch (Exception ex)
            {
                // Si no se puede instalar, la migracion va a fallar con un mensaje claro
                // de postgres; se deja registro y no se oculta el paso.
                _logger.LogWarning(ex, "No se pudo asegurar postgis en la base {Database}; se intentara la migracion de todos modos", database);
            }
        }

        // --- Copia de datos ---

        /// <summary>
        /// Tablas a copiar, en tres clases:
        ///
        /// ConTenant: con columna tenant_id. Se copian las filas del tenant mas las de los
        /// catalogos que viven en esa misma tabla con TenantId = Guid.Empty.
        ///
        /// CatalogoGlobal: sin columna tenant_id y sin ninguna FK hacia una tabla con tenant
        /// (monedas). Es referencia compartida: se copia entera, con los ids de origen, que
        /// son los que las filas copiadas referencian.
        ///
        /// HijaDeTenant: sin columna tenant_id pero colgada de una con tenant
        /// (bienes_garantia cuelga de solicitud_credito). Se copian las filas cuyo padre es
        /// del tenant, que son las unicas que le pertenecen.
        ///
        /// La copia no necesita orden: las claves foraneas de la base nueva se quitan antes
        /// y se devuelven despues. El orden topologico solo lo usa la purga, que corre en la
        /// base compartida con las claves foraneas vivas.
        /// </summary>
        private enum ClaseDeTabla
        {
            ConTenant,
            CatalogoGlobal,
            HijaDeTenant,
        }

        private sealed record TablaACopiar(
            IEntityType EntityType,
            ClaseDeTabla Clase,
            IEntityType? PadreDeTenant = null,
            string? FkAlPadre = null);

        private IReadOnlyList<TablaACopiar> GetTablasACopiar()
        {
            var todas = _sharedDbContext.Model.GetEntityTypes()
                .Where(et => et.GetTableName() != null)
                .ToList();

            var conTenant = todas
                .Where(et => et.FindProperty(TenantIdProperty) != null)
                .Select(et => new TablaACopiar(et, ClaseDeTabla.ConTenant))
                .ToList();

            var nombresConTenant = conTenant
                .Select(t => t.EntityType.ClrType.Name)
                .ToHashSet(StringComparer.Ordinal);

            var sinTenant = todas
                .Where(et => et.FindProperty(TenantIdProperty) == null)
                .ToList();

            var tablas = new List<TablaACopiar>(conTenant);
            foreach (var et in sinTenant)
            {
                var fkAlPadre = et.GetForeignKeys()
                    .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType.Name != et.ClrType.Name
                                       && nombresConTenant.Contains(fk.PrincipalEntityType.ClrType.Name));

                tablas.Add(fkAlPadre == null
                    ? new TablaACopiar(et, ClaseDeTabla.CatalogoGlobal)
                    : new TablaACopiar(et, ClaseDeTabla.HijaDeTenant, fkAlPadre.PrincipalEntityType, fkAlPadre.Properties[0].Name));
            }

            return tablas;
        }

        /// <summary>
        /// Lee las claves foraneas del esquema prestamos tal como las dejaron las
        /// migraciones, con su definicion completa. Se leen de la base compartida porque ahi
        /// siempre estan completas; en la dedicada un reintento las encuentra quitadas. Los
        /// nombres son los mismos en las dos: los genera el mismo conjunto de migraciones.
        /// </summary>
        private static async Task<IReadOnlyList<FkDefinicion>> LeerFksAsync(PrestamosDbContext db, CancellationToken ct)
        {
            const string sql = @"
SELECT conrelid::regclass::text AS tabla,
       conname AS nombre,
       pg_get_constraintdef(oid) AS definicion
FROM pg_constraint
WHERE contype = 'f'
  AND connamespace = 'prestamos'::regnamespace
ORDER BY conrelid::regclass::text, conname";

            return await db.Database.SqlQueryRaw<FkDefinicion>(sql).ToListAsync(ct);
        }

        private sealed record FkDefinicion(string Tabla, string Nombre, string Definicion);

        private static string GetTableName(IEntityType entityType) =>
            entityType.GetTableName() ?? entityType.ClrType.Name;

        private static async Task<TableCopyResult> InvokeCopiarTablaAsync(
            PrestamosDbContext source,
            PrestamosDbContext destination,
            Type clrType,
            Guid tenantId,
            string table,
            bool copiarTodo,
            CancellationToken ct)
        {
            var task = (Task<TableCopyResult>)Core(nameof(CopiarTablaCoreAsync))
                .MakeGenericMethod(clrType)
                .Invoke(null, new object?[] { source, destination, tenantId, table, copiarTodo, ct })!;

            return await task;
        }

        private static async Task<TableCopyResult> InvokeCopiarTablaHijaAsync(
            PrestamosDbContext source,
            PrestamosDbContext destination,
            TablaACopiar tabla,
            Guid tenantId,
            string table,
            CancellationToken ct)
        {
            var idsPadre = await InvokeLeerIdsAsync(source, tabla.PadreDeTenant!.ClrType, tenantId);

            var task = (Task<TableCopyResult>)Core(nameof(CopiarTablaHijaCoreAsync))
                .MakeGenericMethod(tabla.EntityType.ClrType)
                .Invoke(null, new object?[] { source, destination, idsPadre, tabla.FkAlPadre!, table, ct })!;

            return await task;
        }

        private static async Task<HashSet<Guid>> InvokeLeerIdsAsync(PrestamosDbContext db, Type clrType, Guid tenantId)
        {
            var task = (Task<HashSet<Guid>>)Core(nameof(LeerIdsCoreAsync))
                .MakeGenericMethod(clrType)
                .Invoke(null, new object?[] { db, tenantId })!;

            return await task;
        }

        private static async Task InvokeBorrarTodoAsync(DbContext db, Type clrType, CancellationToken ct)
        {
            var task = (Task<long>)Core(nameof(BorrarTodoCoreAsync))
                .MakeGenericMethod(clrType)
                .Invoke(null, new object?[] { db, ct })!;

            await task;
        }

        private static async Task<long> InvokeBorrarTablaAsync(
            DbContext db,
            Type clrType,
            Guid tenantId,
            CancellationToken ct)
        {
            var task = (Task<long>)Core(nameof(BorrarTablaCoreAsync))
                .MakeGenericMethod(clrType)
                .Invoke(null, new object?[] { db, tenantId, ct })!;

            return await task;
        }

        private static async Task<long> InvokeBorrarTablaHijaAsync(
            PrestamosDbContext db,
            Type clrType,
            HashSet<Guid> idsPadre,
            string fkAlPadre,
            CancellationToken ct)
        {
            var task = (Task<long>)Core(nameof(BorrarTablaHijaCoreAsync))
                .MakeGenericMethod(clrType)
                .Invoke(null, new object?[] { db, idsPadre, fkAlPadre, ct })!;

            return await task;
        }

        private static MethodInfo Core(string name) =>
            typeof(TenantDatabaseProvisioner).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException($"No se encontro el metodo interno {name}");

        /// <summary>
        /// Copia una tabla. IgnoreQueryFilters + WHERE explicito: la copia no depende del
        /// tenant del contexto (en esta llamada no hay ninguno fijado). copiarTodo es para
        /// los catalogos globales, que no tienen columna tenant_id.
        /// </summary>
        private static async Task<TableCopyResult> CopiarTablaCoreAsync<TEntity>(
            PrestamosDbContext source,
            PrestamosDbContext destination,
            Guid tenantId,
            string table,
            bool copiarTodo,
            CancellationToken ct) where TEntity : class
        {
            var consulta = source.Set<TEntity>()
                .AsNoTracking()
                .IgnoreQueryFilters();

            var filas = copiarTodo
                ? await consulta.ToListAsync(ct)
                : await consulta.Where(PerteneceAlTenantOEsGlobal<TEntity>(tenantId)).ToListAsync(ct);

            if (filas.Count > 0)
            {
                await destination.AddRangeAsync(filas, ct);
                await destination.SaveChangesAsync(ct);
                destination.ChangeTracker.Clear();
            }

            // El conteo de origen es el de las filas copiadas (nada que ver con el
            // instante de la consulta), y el de destino debe coincidir exactamente:
            // la base nueva todavia no la usa nadie mas. El conteo posterior de la
            // compartida solo sirve para detectar que el tenant escribio durante la copia.
            var origenDespues = await ContarAsync<TEntity>(source, tenantId, copiarTodo, ct);
            var destino = await ContarAsync<TEntity>(destination, tenantId, copiarTodo, ct);

            return new TableCopyResult
            {
                Table = table,
                SourceRows = filas.Count,
                DestinationRows = destino,
                SourceRowsAfterCopy = origenDespues
            };
        }

        /// <summary>
        /// Copia una tabla hija de tenant (sin tenant_id, colgada de una con tenant, como
        /// bienes_garantia): las filas cuyo padre esta entre idsPadre. Se carga la tabla
        /// completa y se filtra en memoria porque sin columna tenant_id no hay WHERE
        /// servible; estas tablas son chicas (una fila por bien, por gestion).
        /// </summary>
        private static async Task<TableCopyResult> CopiarTablaHijaCoreAsync<TEntity>(
            PrestamosDbContext source,
            PrestamosDbContext destination,
            HashSet<Guid> idsPadre,
            string fkAlPadre,
            string table,
            CancellationToken ct) where TEntity : class
        {
            var propiedad = typeof(TEntity).GetProperty(fkAlPadre)
                ?? throw new InvalidOperationException($"La tabla {table} no tiene la FK {fkAlPadre}");

            var todas = await source.Set<TEntity>()
                .AsNoTracking()
                .IgnoreQueryFilters()
                .ToListAsync(ct);

            var filas = todas
                .Where(f => idsPadre.Contains((Guid)propiedad.GetValue(f)!))
                .ToList();

            if (filas.Count > 0)
            {
                await destination.AddRangeAsync(filas, ct);
                await destination.SaveChangesAsync(ct);
                destination.ChangeTracker.Clear();
            }

            var enDestino = await destination.Set<TEntity>()
                .IgnoreQueryFilters()
                .ToListAsync(ct);

            var destino = enDestino.Count(d => idsPadre.Contains((Guid)propiedad.GetValue(d)!));

            return new TableCopyResult
            {
                Table = table,
                SourceRows = filas.Count,
                DestinationRows = destino,
                SourceRowsAfterCopy = filas.Count
            };
        }

        /// <summary>Los ids de las filas del tenant (mas las globales) de una tabla.</summary>
        private static async Task<HashSet<Guid>> LeerIdsCoreAsync<TEntity>(PrestamosDbContext db, Guid tenantId)
            where TEntity : class
        {
            var llave = typeof(TEntity).GetProperty("Id")
                ?? throw new InvalidOperationException($"{typeof(TEntity).Name} no tiene clave primaria Id");

            var filas = await db.Set<TEntity>()
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(PerteneceAlTenantOEsGlobal<TEntity>(tenantId))
                .ToListAsync();

            return filas
                .Select(f => (Guid)llave.GetValue(f)!)
                .ToHashSet();
        }

        private static async Task<long> ContarAsync<TEntity>(PrestamosDbContext db, Guid tenantId, bool esCatalogoGlobal, CancellationToken ct)
            where TEntity : class
        {
            var consulta = db.Set<TEntity>()
                .AsNoTracking()
                .IgnoreQueryFilters();

            return esCatalogoGlobal
                ? await consulta.LongCountAsync(ct)
                : await consulta.Where(PerteneceAlTenantOEsGlobal<TEntity>(tenantId)).LongCountAsync(ct);
        }

        /// <summary>
        /// Borra TODO el contenido de una tabla de la base dedicada. Ahi solo viven las
        /// filas de este tenant y sus catalogos, asi que no hace falta filtro: es la
        /// limpieza de un intento anterior, sin orden porque no hay claves foraneas.
        /// </summary>
        private static async Task<long> BorrarTodoCoreAsync<TEntity>(DbContext db, CancellationToken ct)
            where TEntity : class
        {
            return await db.Set<TEntity>()
                .IgnoreQueryFilters()
                .ExecuteDeleteAsync(ct);
        }

        /// <summary>
        /// Borra las filas del tenant (mas las globales) de una tabla de la base compartida.
        /// Es la purga del respaldo del trial: ahi las claves foraneas siguen vivas y viven
        /// otros tenants, asi que el filtro es obligatorio.
        /// </summary>
        private static async Task<long> BorrarTablaCoreAsync<TEntity>(DbContext db, Guid tenantId, CancellationToken ct)
            where TEntity : class
        {
            return await db.Set<TEntity>()
                .IgnoreQueryFilters()
                .Where(PerteneceAlTenantOEsGlobal<TEntity>(tenantId))
                .ExecuteDeleteAsync(ct);
        }

        /// <summary>
        /// Borra de la base compartida las filas de una hija de tenant cuyo padre es del
        /// tenant. Se filtra en memoria (sin columna tenant_id no hay WHERE servible) tras
        /// cargar la tabla; estas tablas son chicas.
        /// </summary>
        private static async Task<long> BorrarTablaHijaCoreAsync<TEntity>(
            PrestamosDbContext db,
            HashSet<Guid> idsPadre,
            string fkAlPadre,
            CancellationToken ct) where TEntity : class
        {
            var propiedad = typeof(TEntity).GetProperty(fkAlPadre)
                ?? throw new InvalidOperationException($"La tabla no tiene la FK {fkAlPadre}");

            var filas = await db.Set<TEntity>()
                .IgnoreQueryFilters()
                .ToListAsync(ct);

            var aBorrar = filas
                .Where(f => idsPadre.Contains((Guid)propiedad.GetValue(f)!))
                .ToList();

            if (aBorrar.Count > 0)
            {
                db.RemoveRange(aBorrar);
                await db.SaveChangesAsync(ct);
            }

            return aBorrar.Count;
        }

        /// <summary>
        /// La copia arrastra tambien las filas de los catalogos globales (monedas,
        /// entidades_consecutivo), no solo las del tenant. Los hijos copiados
        /// (prestamos, clientes, contratos) referencian esos catalogos por id: si la base
        /// nueva los tuviera sembrados por su cuenta, sus GUID serian otros y las claves
        /// foraneas no resolverian contra nada. Al copiar se conservan los ids de origen.
        /// El borrado previo usa la misma condicion para que un reintento no choque por
        /// claves primarias duplicadas.
        /// </summary>
        private static Expression<Func<TEntity, bool>> PerteneceAlTenantOEsGlobal<TEntity>(Guid tenantId)
            where TEntity : class
        {
            return e => EF.Property<Guid>(e, TenantIdProperty) == tenantId
                     || EF.Property<Guid>(e, TenantIdProperty) == TenantIdGlobal;
        }

        // --- Orden de tablas ---

        /// <summary>
        /// Ordena las tablas de forma que cada una quede despues de las que referencia
        /// (Kahn sobre claves foraneas). Las que sobran son las que forman ciclos: no hay
        /// orden posible para ellas, y la purga las trata aparte (anula sus FKs primero).
        /// </summary>
        private static OrdenDeTablas TopologicalOrder(IReadOnlyList<TablaACopiar> tablas)
        {
            var porEntityType = tablas.ToDictionary(t => t.EntityType, t => t);
            var pendientes = tablas.ToDictionary(t => t, _ => 0);
            var dependientes = tablas.ToDictionary(t => t, _ => new List<TablaACopiar>());

            foreach (var tabla in tablas)
            {
                foreach (var fk in tabla.EntityType.GetForeignKeys())
                {
                    var principal = fk.PrincipalEntityType;
                    if (!ReferenceEquals(principal, tabla.EntityType) && porEntityType.ContainsKey(principal))
                    {
                        dependientes[porEntityType[principal]].Add(tabla);
                        pendientes[tabla]++;
                    }
                }
            }

            var cola = new Queue<TablaACopiar>(pendientes.Where(p => p.Value == 0).Select(p => p.Key));
            var orden = new List<TablaACopiar>(tablas.Count);

            while (cola.Count > 0)
            {
                var actual = cola.Dequeue();
                orden.Add(actual);

                foreach (var dependiente in dependientes[actual])
                {
                    if (--pendientes[dependiente] == 0)
                    {
                        cola.Enqueue(dependiente);
                    }
                }
            }

            // Un ciclo de claves foraneas no se puede ordenar: registro_gestion y
            // agenda_gestion se referencian entre si, y pagos con agendas tambien. Las
            // que sobran del sort son el grupo del ciclo: se devuelven aparte para que la
            // purga anule sus FKs antes de borrar (la copia no las necesita: copia sin FKs).
            IReadOnlyList<TablaACopiar> grupoCiclo = Array.Empty<TablaACopiar>();
            if (orden.Count < tablas.Count)
            {
                var puestas = new HashSet<TablaACopiar>(orden);
                grupoCiclo = tablas.Where(t => !puestas.Contains(t)).ToList();
                orden.AddRange(grupoCiclo);
            }

            return new OrdenDeTablas(orden, grupoCiclo);
        }

        /// <summary>El orden de borrado y las tablas que forman ciclos de claves foraneas.</summary>
        private sealed record OrdenDeTablas(IReadOnlyList<TablaACopiar> Orden, IReadOnlyList<TablaACopiar> GrupoCiclo);

        /// <summary>
        /// Anula en la base compartida las FKs nullable de las filas del tenant que apuntan
        /// a otra tabla del mismo ciclo. Sin esto no hay orden de borrado posible: la que
        /// se borre primero bloquea a las filas de la otra que todavia la referencian.
        /// Los nombres de tabla y columna salen del modelo (snake_case, no entrada de
        /// usuario); solo el tenant va como parametro.
        /// </summary>
        private static async Task AnularFksDeCicloDeAsync(
            PrestamosDbContext db,
            TablaACopiar tabla,
            IReadOnlyList<TablaACopiar> grupoCiclo,
            Guid tenantId,
            CancellationToken ct)
        {
            var nombresEnCiclo = grupoCiclo
                .Select(t => t.EntityType.ClrType.Name)
                .ToHashSet(StringComparer.Ordinal);

            var entityType = tabla.EntityType;
            var storeObject = StoreObjectIdentifier.Table(
                entityType.GetTableName()!,
                entityType.GetSchema() ?? entityType.Model.GetDefaultSchema());
            var esquema = entityType.GetSchema() ?? entityType.Model.GetDefaultSchema() ?? "public";
            var nombreTabla = entityType.GetTableName();
            var columnaTenant = entityType.FindProperty(TenantIdProperty)?.GetColumnName(storeObject);

            foreach (var fk in entityType.GetForeignKeys())
            {
                if (fk.PrincipalEntityType.ClrType.Name == entityType.ClrType.Name
                    || !nombresEnCiclo.Contains(fk.PrincipalEntityType.ClrType.Name))
                    continue;

                var propiedad = fk.Properties[0];
                if (!propiedad.IsNullable || columnaTenant == null)
                    continue;

                var columna = propiedad.GetColumnName(storeObject);
                if (columna == null)
                    continue;

                await db.Database.ExecuteSqlRawAsync(
                    $"UPDATE {esquema}.{nombreTabla} SET {columna} = NULL WHERE {columnaTenant} = @tenant",
                    new NpgsqlParameter("tenant", tenantId), ct);
            }
        }

        private static void Validar(TenantDatabaseProvisionRequest request)
        {
            if (request.TenantId == Guid.Empty)
                throw new ArgumentException("tenantId es obligatorio");

            if (!string.Equals(request.ProductCode, ProductoPrestamos, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"Producto no soportado: '{request.ProductCode}'");

            if (!IdentificadorValido.IsMatch(request.DatabaseName))
                throw new ArgumentException(
                    $"Nombre de base invalido: '{request.DatabaseName}'. Debe empezar por letra y tener solo letras, digitos y guion bajo (3 a 63 caracteres)");

            if (!IdentificadorValido.IsMatch(request.Username))
                throw new ArgumentException($"Nombre de rol invalido: '{request.Username}'");

            if (string.IsNullOrWhiteSpace(request.Password))
                throw new ArgumentException("La clave del rol dedicado es obligatoria");

            if (string.IsNullOrWhiteSpace(request.Host))
                throw new ArgumentException("El host de la base dedicada es obligatorio");
        }
    }
}
