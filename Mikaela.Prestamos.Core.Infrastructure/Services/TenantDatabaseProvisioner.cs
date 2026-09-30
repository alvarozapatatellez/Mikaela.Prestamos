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
                    var tablas = GetTablasACopiar();
                    _logger.LogInformation(
                        "Aprovisionando la base {Database} para el tenant {TenantId}: {Tablas} tablas ({Catalogos} catalogos globales)",
                        request.DatabaseName, request.TenantId, tablas.Count,
                        tablas.Count(t => t.EsCatalogoGlobal));

                    // Un intento anterior pudo dejar filas a medias; se limpian para que
                    // el reintento no choque por claves primarias duplicadas.
                    foreach (var tabla in tablas)
                    {
                        await InvokeBorrarTablaAsync(
                            dedicated, tabla.EntityType.ClrType, request.TenantId, tabla.EsCatalogoGlobal, ct);
                    }

                    foreach (var tabla in tablas)
                    {
                        var table = GetTableName(tabla.EntityType);
                        var copy = await InvokeCopiarTablaAsync(
                            _sharedDbContext, dedicated, tabla.EntityType.ClrType, request.TenantId,
                            table, tabla.EsCatalogoGlobal, tabla.PropertyCiclo, ct);

                        if (copy.DestinationRows > 0)
                        {
                            result.TablesWithData++;
                            result.TotalRowsCopied += copy.DestinationRows;
                        }

                        result.SourceTotalAfterCopy += copy.SourceRowsAfterCopy;
                        result.Tables[table] = copy;
                    }

                    // Segunda pasada de las tablas en ciclo: sus filas ya estan en la base
                    // nueva, pero con la FK al ciclo en null. Ahora que ambos lados existen se
                    // restauran los valores reales. Se hace con UPDATE ... FROM emparejando
                    // por clave primaria, que es la unica que no cambia al copiar.
                    foreach (var tabla in tablas.Where(t => t.EnCiclo))
                    {
                        await InvokeRestaurarFkCicloAsync(dedicated, tabla.EntityType, _logger, ct);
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
                // las claves foraneas (varias estan en Restrict). Solo las tablas con
                // tenant: los catalogos globales no son del tenant y no se tocan.
                var ordenInverso = GetTablasACopiar()
                    .Where(t => !t.EsCatalogoGlobal)
                    .Reverse();

                foreach (var tabla in ordenInverso)
                {
                    var table = GetTableName(tabla.EntityType);
                    var borradas = await InvokeBorrarTablaAsync(
                        _sharedDbContext, tabla.EntityType.ClrType, tenantId, false, cancellationToken);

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
        /// Tablas a copiar, en orden de dependencia: cada una despues de las que referencia.
        /// La copia las recorre asi (padres antes que hijos) y la purga al reves (hijos antes
        /// que padres, que es lo que exigen las claves foraneas).
        ///
        /// Son dos clases de tablas:
        ///
        /// 1. Con columna tenant_id: se copian las filas del tenant mas las de los catalogos
        ///    globales que viven en esa misma tabla con TenantId = Guid.Empty.
        ///
        /// 2. Sin columna tenant_id: solo los catalogos globales. Se distinguen de los datos
        ///    sin tenant (bienes_garantia) porque un catalogo no tiene ninguna FK hacia una
        ///    entidad con tenant: esreferencia compartida, no dato de negocio. Los prestamos y
        ///    las solicitudes copiados apuntan a esos ids, asi que si la base nueva los tuviera
        ///    sembrados por su cuenta (Guid.NewGuid) sus claves foraneas no resolverian.
        /// </summary>
        private IReadOnlyList<TablaACopiar> GetTablasACopiar()
        {
            var todas = _sharedDbContext.Model.GetEntityTypes()
                .Where(et => et.GetTableName() != null)
                .ToList();

            var conTenant = todas
                .Where(et => et.FindProperty(TenantIdProperty) != null)
                .Select(et => new TablaACopiar(et, false))
                .ToList();

            var nombresConTenant = conTenant
                .Select(t => t.EntityType.ClrType.Name)
                .ToHashSet(StringComparer.Ordinal);

            var catalogosGlobales = todas
                .Where(et => et.FindProperty(TenantIdProperty) == null)
                .Where(et => !TieneFkHaciaEntidadConTenant(et, nombresConTenant))
                .Select(et => new TablaACopiar(et, true))
                .ToList();

            return TopologicalOrder(conTenant.Concat(catalogosGlobales).ToList());
        }

        /// <summary>
        /// Tabla a copiar, si es un catalogo global (sin columna tenant_id) y si esta
        /// metida en un ciclo de claves foraneas (necesita copiarse en dos pasadas).
        /// </summary>
        private sealed record TablaACopiar(IEntityType EntityType, bool EsCatalogoGlobal, bool EnCiclo = false)
        {
            /// <summary>
            /// Nombre de la FK que apunta dentro del propio ciclo, o null si no hay ciclo.
            /// Es la que se anula en la primera pasada.
            /// </summary>
            public string? PropertyCiclo => EnCiclo ? NombreDeLaFkAlCiclo() : null;

            private string? NombreDeLaFkAlCiclo()
            {
                var enCiclo = EntityType.GetForeignKeys()
                    .Where(fk => fk.PrincipalEntityType.ClrType.Name == EntityType.ClrType.Name
                              || !TieneColumnaTenant(fk.PrincipalEntityType))
                    .Select(fk => fk.Properties[0].Name)
                    .ToList();

                // Solo las FKs whose principal table is also in the cycle matter. Un ciclo
                // minimo es A -> B -> A; se toma la FK cuyo principal vuelve a la misma
                // entidad via otra tabla del grupo, que es la unica que puede fallar.
                return enCiclo.FirstOrDefault(nombre =>
                    EntityType.GetForeignKeys()
                        .Where(fk => fk.Properties[0].Name == nombre)
                        .Select(fk => fk.PrincipalEntityType.ClrType.Name)
                        .Any(principal => EsDelMismoGrupo(EntityType, principal)));
            }

            /// <summary>
            /// Dos entidades son del mismo grupo si alguna FK de una apunta a la otra o al
            /// reves. Detecta el par A -> B -> A que hace el ciclo.
            /// </summary>
            private static bool EsDelMismoGrupo(IEntityType a, string nombrePrincipal)
            {
                var b = a.Model.GetEntityTypes()
                    .FirstOrDefault(et => et.ClrType.Name == nombrePrincipal);

                if (b == null)
                    return false;

                var bEsHijoDeA = b.GetForeignKeys()
                    .Any(fk => fk.PrincipalEntityType.ClrType == a.ClrType);
                var aEsHijoDeB = a.GetForeignKeys()
                    .Any(fk => fk.PrincipalEntityType.ClrType == b.ClrType);

                return bEsHijoDeA && aEsHijoDeB;
            }
        }

        private static bool TieneColumnaTenant(IEntityType entityType) =>
            entityType.FindProperty(TenantIdProperty) != null;

        /// <summary>
        /// True si la entidad referencia (directamente) alguna entidad con columna tenant_id.
        /// Sirve para no tratar como catalogo global una tabla de negocio que simplemente no
        /// tenga tenant propio (bienes_garantia cuelga de solicitud_credito).
        /// </summary>
        private static bool TieneFkHaciaEntidadConTenant(IEntityType entityType, HashSet<string> clrTypesConTenant)
        {
            return entityType.GetForeignKeys().Any(fk =>
                fk.PrincipalEntityType.ClrType.Name != entityType.ClrType.Name
                && clrTypesConTenant.Contains(fk.PrincipalEntityType.ClrType.Name));
        }

        private static string GetTableName(IEntityType entityType) =>
            entityType.GetTableName() ?? entityType.ClrType.Name;

        private static async Task<TableCopyResult> InvokeCopiarTablaAsync(
            PrestamosDbContext source,
            PrestamosDbContext destination,
            Type clrType,
            Guid tenantId,
            string table,
            bool esCatalogoGlobal,
            string? fkDelCiclo,
            CancellationToken ct)
        {
            var task = (Task<TableCopyResult>)Core(nameof(CopiarTablaCoreAsync))
                .MakeGenericMethod(clrType)
                .Invoke(null, new object?[] { source, destination, tenantId, table, esCatalogoGlobal, fkDelCiclo, ct })!;

            return await task;
        }

        /// <summary>
        /// Segunda pasada de una tabla metida en un ciclo de claves foraneas: sus filas se
        /// copiaron con la FK al ciclo en null y ahora se restauran. UPDATE ... FROM
        /// emparejando por clave primaria, que es lo unico que no cambia al copiar: la fila
        /// con la misma PK en la base nueva es la misma fila de la base compartida.
        /// </summary>
        private static async Task InvokeRestaurarFkCicloAsync(
            PrestamosDbContext db,
            IEntityType entityType,
            ILogger logger,
            CancellationToken ct)
        {
            var tabla = entityType.GetTableName();
            if (tabla == null || db.Model.FindEntityType(entityType.ClrType)?.FindProperty(TenantIdProperty) == null)
                return;

            var conCiclo = entityType.ClrType.GetProperties()
                .Where(p => p.PropertyType == typeof(Guid?) && p.Name.EndsWith("Id", StringComparison.Ordinal))
                .Where(p => entityType.GetForeignKeys()
                    .Any(fk => fk.Properties.Count == 1
                            && fk.Properties[0].Name == p.Name
                            && fk.PrincipalEntityType.ClrType != entityType.ClrType
                            && db.Model.FindEntityType(fk.PrincipalEntityType.ClrType)
                                ?.FindProperty(TenantIdProperty) != null))
                .Select(p => p.Name)
                .ToList();

            foreach (var propiedad in conCiclo)
            {
                var sql = $@"
UPDATE {Quote(tabla)} AS d
SET {Quote(propiedad.Replace("Id", "id", StringComparison.Ordinal))} = s.{Quote(propiedad.Replace("Id", "id", StringComparison.Ordinal))}
FROM {Quote(tabla)} AS s
WHERE d.id = s.id
  AND d.{Quote(propiedad.Replace("Id", "id", StringComparison.Ordinal))} IS NULL
  AND s.{Quote(propiedad.Replace("Id", "id", StringComparison.Ordinal))} IS NOT NULL";

                var afectadas = await db.Database.ExecuteSqlRawAsync(sql, ct);
                if (afectadas > 0)
                {
                    logger.LogInformation(
                        "Restaurada la FK {Propiedad} en {Tabla} de la base dedicada: {Filas} filas",
                        propiedad, tabla, afectadas);
                }
            }
        }

        private static string Quote(string identifier) => $"\"{identifier}\"";

        private static async Task<long> InvokeBorrarTablaAsync(
            DbContext db,
            Type clrType,
            Guid tenantId,
            bool esCatalogoGlobal,
            CancellationToken ct)
        {
            var task = (Task<long>)Core(nameof(BorrarTablaCoreAsync))
                .MakeGenericMethod(clrType)
                .Invoke(null, new object?[] { db, tenantId, esCatalogoGlobal, ct })!;

            return await task;
        }

        private static MethodInfo Core(string name) =>
            typeof(TenantDatabaseProvisioner).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException($"No se encontro el metodo interno {name}");

        /// <summary>
        /// Copia una tabla del tenant. IgnoreQueryFilters + WHERE explicito: la copia no
        /// depende del tenant del contexto (en esta llamada no hay ninguno fijado).
        /// Un catalogo global (monedas) no tiene columna tenant_id, asi que se copia entero.
        /// </summary>
        private static async Task<TableCopyResult> CopiarTablaCoreAsync<TEntity>(
            PrestamosDbContext source,
            PrestamosDbContext destination,
            Guid tenantId,
            string table,
            bool esCatalogoGlobal,
            string? fkDelCiclo,
            CancellationToken ct) where TEntity : class
        {
            var consulta = source.Set<TEntity>()
                .AsNoTracking()
                .IgnoreQueryFilters();

            var filas = esCatalogoGlobal
                ? await consulta.ToListAsync(ct)
                : await consulta.Where(PerteneceAlTenantOEsGlobal<TEntity>(tenantId)).ToListAsync(ct);

            // En una tabla metida en ciclo la FK al otro lado no se puede respetar todavia
            // (aun no se copio). Se anula y se restaura despues con un UPDATE por PK.
            if (fkDelCiclo != null)
            {
                var propiedad = typeof(TEntity).GetProperty(fkDelCiclo);
                if (propiedad?.CanWrite == true)
                {
                    foreach (var fila in filas)
                    {
                        propiedad.SetValue(fila, null);
                    }
                }
            }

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
            var origenDespues = await ContarAsync<TEntity>(source, tenantId, esCatalogoGlobal, ct);
            var destino = await ContarAsync<TEntity>(destination, tenantId, esCatalogoGlobal, ct);

            return new TableCopyResult
            {
                Table = table,
                SourceRows = filas.Count,
                DestinationRows = destino,
                SourceRowsAfterCopy = origenDespues
            };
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

        private static async Task<long> BorrarTablaCoreAsync<TEntity>(DbContext db, Guid tenantId, bool esCatalogoGlobal, CancellationToken ct)
            where TEntity : class
        {
            var consulta = db.Set<TEntity>()
                .IgnoreQueryFilters();

            return esCatalogoGlobal
                ? await consulta.ExecuteDeleteAsync(ct)
                : await consulta.Where(PerteneceAlTenantOEsGlobal<TEntity>(tenantId)).ExecuteDeleteAsync(ct);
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
        private static IReadOnlyList<TablaACopiar> TopologicalOrder(IReadOnlyList<TablaACopiar> tablas)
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

            // Un ciclo de claves foraneas no se puede ordenar. registro_gestion y
            // agenda_gestion se referencian entre si (agenda_gestion_id en una,
            // registro_gestion_id en la otra), asi que no hay orden que satisfaga
            // ambas. Esas tablas se copian igual, pero la copia va en pasadas: la
            // primera pasada las deja con su FK al ciclo en null, y una segunda
            // pasada actualiza esos valores cuando el otro lado ya existe. Por eso
            // quedan al final: no se pueden copiar del todo en la primera pasada.
            if (orden.Count < tablas.Count)
            {
                var puestas = new HashSet<TablaACopiar>(orden);
                orden.AddRange(tablas.Where(t => !puestas.Contains(t))
                                       .Select(t => t with { EnCiclo = true }));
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
