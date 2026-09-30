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
                    await dedicated.Database.MigrateAsync(ct);
                    result.SchemaMigrated = true;

                    // 3. Copia de las filas del tenant y de los catalogos globales.
                    var tablas = GetTenantScopedEntityTypes();
                    _logger.LogInformation(
                        "Aprovisionando la base {Database} para el tenant {TenantId}: {Tablas} tablas con tenant_id",
                        request.DatabaseName, request.TenantId, tablas.Count);

                    // Un intento anterior pudo dejar filas a medias; se limpian para que
                    // el reintento no choque por claves primarias duplicadas.
                    foreach (var entityType in tablas)
                    {
                        await InvokeBorrarTablaAsync(dedicated, entityType.ClrType, request.TenantId, ct);
                    }

                    foreach (var entityType in tablas)
                    {
                        var table = GetTableName(entityType);
                        var copy = await InvokeCopiarTablaAsync(
                            _sharedDbContext, dedicated, entityType.ClrType, request.TenantId, table, ct);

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

                    // 4. Verificacion: cada tabla debe tener en la base nueva exactamente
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

                // Al reves que la copia: primero las tablas hijas, para no chocar con
                // las claves foraneas (varias estan en Restrict).
                var ordenInverso = GetTenantScopedEntityTypes().Reverse();

                foreach (var entityType in ordenInverso)
                {
                    var table = GetTableName(entityType);
                    var borradas = await InvokeBorrarTablaAsync(_sharedDbContext, entityType.ClrType, tenantId, cancellationToken);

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
        /// Tablas con columna tenant_id, en orden de dependencia: cada una despues de las
        /// que referencia. La copia las recorre asi (padres antes que hijos) y la purga las
        /// recorre al reves (hijos antes que padres, que es lo que exigen las claves foraneas).
        /// </summary>
        private IReadOnlyList<IEntityType> GetTenantScopedEntityTypes()
        {
            var tablas = _sharedDbContext.Model.GetEntityTypes()
                .Where(et => et.GetTableName() != null)
                .Where(et => et.FindProperty(TenantIdProperty) != null)
                .ToList();

            return TopologicalOrder(tablas);
        }

        private static string GetTableName(IEntityType entityType) =>
            entityType.GetTableName() ?? entityType.ClrType.Name;

        private static async Task<TableCopyResult> InvokeCopiarTablaAsync(
            PrestamosDbContext source,
            PrestamosDbContext destination,
            Type clrType,
            Guid tenantId,
            string table,
            CancellationToken ct)
        {
            var task = (Task<TableCopyResult>)Core(nameof(CopiarTablaCoreAsync))
                .MakeGenericMethod(clrType)
                .Invoke(null, new object?[] { source, destination, tenantId, table, ct })!;

            return await task;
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

        private static MethodInfo Core(string name) =>
            typeof(TenantDatabaseProvisioner).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException($"No se encontro el metodo interno {name}");

        /// <summary>
        /// Copia una tabla del tenant. IgnoreQueryFilters + WHERE explicito: la copia no
        /// depende del tenant del contexto (en esta llamada no hay ninguno fijado).
        /// </summary>
        private static async Task<TableCopyResult> CopiarTablaCoreAsync<TEntity>(
            PrestamosDbContext source,
            PrestamosDbContext destination,
            Guid tenantId,
            string table,
            CancellationToken ct) where TEntity : class
        {
            var filas = await source.Set<TEntity>()
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(PerteneceAlTenantOEsGlobal<TEntity>(tenantId))
                .ToListAsync(ct);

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
            var origenDespues = await ContarAsync<TEntity>(source, tenantId, ct);
            var destino = await ContarAsync<TEntity>(destination, tenantId, ct);

            return new TableCopyResult
            {
                Table = table,
                SourceRows = filas.Count,
                DestinationRows = destino,
                SourceRowsAfterCopy = origenDespues
            };
        }

        private static async Task<long> ContarAsync<TEntity>(PrestamosDbContext db, Guid tenantId, CancellationToken ct)
            where TEntity : class
        {
            return await db.Set<TEntity>()
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(PerteneceAlTenantOEsGlobal<TEntity>(tenantId))
                .LongCountAsync(ct);
        }

        private static async Task<long> BorrarTablaCoreAsync<TEntity>(DbContext db, Guid tenantId, CancellationToken ct)
            where TEntity : class
        {
            return await db.Set<TEntity>()
                .IgnoreQueryFilters()
                .Where(PerteneceAlTenantOEsGlobal<TEntity>(tenantId))
                .ExecuteDeleteAsync(ct);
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
        /// (Kahn sobre claves foraneas).
        /// </summary>
        private static IReadOnlyList<IEntityType> TopologicalOrder(IReadOnlyList<IEntityType> entityTypes)
        {
            var pendientes = entityTypes.ToDictionary(et => et, _ => 0);
            var dependientes = entityTypes.ToDictionary(et => et, _ => new List<IEntityType>());

            foreach (var entityType in entityTypes)
            {
                foreach (var fk in entityType.GetForeignKeys())
                {
                    var principal = fk.PrincipalEntityType;
                    if (!ReferenceEquals(principal, entityType) && dependientes.ContainsKey(principal))
                    {
                        dependientes[principal].Add(entityType);
                        pendientes[entityType]++;
                    }
                }
            }

            var cola = new Queue<IEntityType>(pendientes.Where(p => p.Value == 0).Select(p => p.Key));
            var orden = new List<IEntityType>(entityTypes.Count);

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

            // Un ciclo de claves foraneas no deberia existir. Si aparece, las tablas que
            // quedaron fuera se procesan al final en vez de omitirlas.
            if (orden.Count < entityTypes.Count)
            {
                var puestas = new HashSet<IEntityType>(orden);
                orden.AddRange(entityTypes.Where(et => !puestas.Contains(et)));
            }

            return orden;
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
