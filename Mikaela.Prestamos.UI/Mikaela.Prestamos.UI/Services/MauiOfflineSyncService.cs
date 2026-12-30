using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Shared.Models;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    public class MauiOfflineSyncService : IOfflineSyncService, IDisposable
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IConnectivityMonitor _connectivity;
        private readonly ILogger<MauiOfflineSyncService> _logger;
        private readonly SemaphoreSlim _syncLock = new(1, 1);
        private bool _disposed;
        private DateTime? _lastSyncCompletedUtc;
        private bool _initialSetupCompleted;

        public bool IsOnline => _connectivity.IsOnline;
        public bool IsSyncing { get; private set; }
        public int PendingCount { get; private set; }
        public int PendingErrorCount { get; private set; }
        public string? LastErrorMessage { get; private set; }
        public string? SyncMessage { get; private set; }

        public event EventHandler? StateChanged;

        public MauiOfflineSyncService(
            IServiceProvider serviceProvider,
            IConnectivityMonitor connectivity,
            ILogger<MauiOfflineSyncService> logger)
        {
            _serviceProvider = serviceProvider;
            _connectivity = connectivity;
            _logger = logger;
            _connectivity.StatusChanged += OnConnectivityChanged;
        }

        private void OnConnectivityChanged(object? sender, NetworkStatus status)
        {
            RaiseStateChanged();

            if (status != NetworkStatus.Online)
                return;

            // Evita encadenar sincronizaciones automáticas por reconfiguración/flap de red:
            // si ya hay una en curso o una terminó hace menos de un minuto, no relanzar otra.
            if (IsSyncing)
                return;
            if (_lastSyncCompletedUtc is { } last && DateTime.UtcNow - last < TimeSpan.FromSeconds(60))
                return;

            // Sincronizar al recuperar conexión, pero no si nunca se ha hecho setup inicial
            // (el modal de bienvenida se encarga de eso).
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(2));
                    if (!await NeedsInitialSetupAsync(CancellationToken.None))
                    {
                        await RunSyncAsync(null, CancellationToken.None);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al sincronizar por reconexión");
                }
            });
        }

        public async Task<bool> NeedsInitialSetupAsync(CancellationToken ct = default)
        {
            using var scope = _serviceProvider.CreateScope();
            var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<LocalDbContext>>();
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            await db.Database.EnsureCreatedAsync(ct);
            await LocalDbMigrationHelper.ApplyAsync(db, _logger, ct);

            var tieneClientes = await db.Clientes.AnyAsync(ct);
            var tieneRutas = await db.Rutas.AnyAsync(ct);
            return !tieneClientes && !tieneRutas;
        }

        public async Task RunInitialSetupAsync(IProgress<string>? progress = null, CancellationToken ct = default)
        {
            // Setup cooperativo: si otra instancia del layout ya arrancó el setup o hay una
            // sincronización en curso, esperar por el lock (que siempre se libera en finally)
            // en lugar de fallar, e indicarlo en el progreso para que el modal lo muestre.
            if (!await _syncLock.WaitAsync(0, ct))
            {
                Publish(progress,"Esperando a que termine la sincronización inicial...");
                if (!await _syncLock.WaitAsync(TimeSpan.FromMinutes(10), ct))
                {
                    throw new InvalidOperationException("La sincronización anterior no finalizó. Reintenta en unos segundos.");
                }
            }

            try
            {
                // Si otro proceso terminó el setup mientras esperábamos por el lock,
                // no duplicar el trabajo.
                if (_initialSetupCompleted)
                    return;

                SetSyncing(true);
                Publish(progress,"Preparando base de datos local...");

                using var scope = _serviceProvider.CreateScope();
                var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<LocalDbContext>>();
                await using var db = await dbFactory.CreateDbContextAsync(ct);
                await db.Database.EnsureCreatedAsync(ct);
                await LocalDbMigrationHelper.ApplyAsync(db, _logger, ct);

                await RunCatalogSyncAsync(scope, progress, ct);
                await PullRoutesAsync(scope, progress, ct);

                Publish(progress,"Listo");
                _initialSetupCompleted = true;
            }
            finally
            {
                await RefreshPendingCountAsync();
                SetSyncing(false);
                _syncLock.Release();
                _lastSyncCompletedUtc = DateTime.UtcNow;
            }
        }

        public async Task RunSyncAsync(IProgress<string>? progress = null, CancellationToken ct = default)
        {
            if (!_connectivity.IsOnline)
            {
                Publish(progress,"Sin conexión a internet");
                return;
            }

            if (!await _syncLock.WaitAsync(0, ct))
            {
                Publish(progress,"Ya hay una sincronización en curso");
                return;
            }

            try
            {
                SetSyncing(true);
                Publish(progress,"Sincronizando...");

                using var scope = _serviceProvider.CreateScope();

                // 1. Subir cambios pendientes
                var operaciones = scope.ServiceProvider.GetRequiredService<IOperacionSyncService>();
                Publish(progress,"Subiendo cambios...");
                var push = await operaciones.SincronizarCambiosPendientesAsync(ct);
                if (push.Subidas > 0)
                    Publish(progress,$"{push.Subidas} cambios subidos");
                if (push.Descartados > 0)
                    Publish(progress, $"{push.Descartados} cambios obsoletos descartados: la pieza local ya no existe porque el servidor la reemplazó al re-descargar las rutas");

                // 2. Refrescar catálogos
                await RunCatalogSyncAsync(scope, progress, ct);

                // 3. Bajar rutas del día
                await PullRoutesAsync(scope, progress, ct);

                Publish(progress,"Sincronización finalizada");
            }
            finally
            {
                await RefreshPendingCountAsync();
                SetSyncing(false);
                _syncLock.Release();
                _lastSyncCompletedUtc = DateTime.UtcNow;
            }
        }

        private async Task RunCatalogSyncAsync(IServiceScope scope, IProgress<string>? progress, CancellationToken ct)
        {
            var catalogSync = scope.ServiceProvider.GetRequiredService<ICatalogSyncService>();
            var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

            Publish(progress,"Sincronizando clientes...");
            var clientes = await catalogSync.SyncClientesAsync(ct);
            Publish(progress,clientes.Success ? $"Clientes: {clientes.RecordCount}" : "Clientes: error");

            Publish(progress,"Sincronizando gestores...");
            var gestores = await catalogSync.SyncGestoresAsync(ct);
            Publish(progress,gestores.Success ? $"Gestores: {gestores.RecordCount}" : "Gestores: error");

            Publish(progress,"Sincronizando parámetros...");
            var parametros = await catalogSync.SyncParametrosAsync(ct);
            Publish(progress,parametros.Success ? $"Parámetros: {parametros.RecordCount}" : "Parámetros: error");

            Publish(progress,"Sincronizando tipos de cambio...");
            var tiposCambio = await catalogSync.SyncTiposCambioAsync(ct);
            Publish(progress,tiposCambio.Success ? $"Tipos de cambio: {tiposCambio.RecordCount}" : "Tipos de cambio: error");

            Publish(progress,"Sincronizando permisos...");
            var permisos = await catalogSync.SyncPermisosAsync(ct);
            Publish(progress,permisos.Success ? $"Permisos: {permisos.RecordCount}" : "Permisos: error");
        }

        private async Task PullRoutesAsync(IServiceScope scope, IProgress<string>? progress, CancellationToken ct)
        {
            var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
            var user = await auth.GetCurrentUserAsync();
            if (user is null)
            {
                Publish(progress,"No se pudo identificar al usuario");
                return;
            }

            Publish(progress,"Descargando rutas del día...");
            var operaciones = scope.ServiceProvider.GetRequiredService<IOperacionSyncService>();
            var result = await operaciones.DescargarRutasDelDiaAsync(user.UserId.ToString(), progress, ct);
            Publish(progress,result.Success ? $"Rutas descargadas: {result.Descargadas}" : "Rutas: error");
        }

        private async Task RefreshPendingCountAsync()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<LocalDbContext>>();
                await using var db = await dbFactory.CreateDbContextAsync(CancellationToken.None);
                PendingCount = await db.SyncQueue.CountAsync(CancellationToken.None)
                    + await db.Visitas.CountAsync(v => !v.IsSynced, CancellationToken.None)
                    + await db.Pagos.CountAsync(p => !p.IsSynced, CancellationToken.None);

                // Los items que fallaron se quedan en la cola y se reintentan en cada
                // sincronizacion. Sin esto el badge queda en rojo sin explicar por que,
                // que es como se descubre un fallo semanas despues.
                PendingErrorCount = await db.SyncQueue.CountAsync(
                    q => q.ErrorMessage != null, CancellationToken.None);

                var fallido = await db.SyncQueue
                    .Where(q => q.ErrorMessage != null)
                    .OrderByDescending(q => q.LastAttemptAt ?? DateTime.MinValue)
                    .Select(q => new { q.EntityType, q.ErrorMessage, q.RetryCount })
                    .FirstOrDefaultAsync(CancellationToken.None);

                LastErrorMessage = fallido is null
                    ? null
                    : $"{fallido.EntityType} - intento {fallido.RetryCount}: {fallido.ErrorMessage}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error contando pendientes");
                PendingCount = 0;
                PendingErrorCount = 0;
                LastErrorMessage = null;
            }
            RaiseStateChanged();
        }

        private void Publish(IProgress<string>? progress, string message)
        {
            // El mensaje queda disponible para la barra de sincronización (texto en la parte
            // inferior) además de reenviarse al progreso del llamador si lo provee.
            SyncMessage = message;
            RaiseStateChanged();
            progress?.Report(message);
        }

        private void SetSyncing(bool value)
        {
            IsSyncing = value;
            RaiseStateChanged();
        }

        private void RaiseStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);

        public void Dispose()
        {
            if (_disposed) return;
            _connectivity.StatusChanged -= OnConnectivityChanged;
            _syncLock.Dispose();
            _disposed = true;
        }
    }
}
