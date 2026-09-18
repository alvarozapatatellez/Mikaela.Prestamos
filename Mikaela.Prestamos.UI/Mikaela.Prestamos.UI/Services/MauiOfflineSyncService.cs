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

        public bool IsOnline => _connectivity.IsOnline;
        public bool IsSyncing { get; private set; }
        public int PendingCount { get; private set; }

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
            if (status == NetworkStatus.Online)
            {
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
            await _syncLock.WaitAsync(ct);
            try
            {
                SetSyncing(true);
                progress?.Report("Preparando base de datos local...");

                using var scope = _serviceProvider.CreateScope();
                var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<LocalDbContext>>();
                await using var db = await dbFactory.CreateDbContextAsync(ct);
                await db.Database.EnsureCreatedAsync(ct);
                await LocalDbMigrationHelper.ApplyAsync(db, _logger, ct);

                await RunCatalogSyncAsync(scope, progress, ct);
                await PullRoutesAsync(scope, progress, ct);

                progress?.Report("Listo");
            }
            finally
            {
                await RefreshPendingCountAsync();
                SetSyncing(false);
            }
        }

        public async Task RunSyncAsync(IProgress<string>? progress = null, CancellationToken ct = default)
        {
            if (!_connectivity.IsOnline)
            {
                progress?.Report("Sin conexión a internet");
                return;
            }

            if (!await _syncLock.WaitAsync(0, ct))
            {
                progress?.Report("Ya hay una sincronización en curso");
                return;
            }

            try
            {
                SetSyncing(true);
                progress?.Report("Sincronizando...");

                using var scope = _serviceProvider.CreateScope();

                // 1. Subir cambios pendientes
                var operaciones = scope.ServiceProvider.GetRequiredService<IOperacionSyncService>();
                progress?.Report("Subiendo cambios...");
                var push = await operaciones.SincronizarCambiosPendientesAsync(ct);
                if (push.Subidas > 0)
                    progress?.Report($"{push.Subidas} cambios subidos");

                // 2. Refrescar catálogos
                await RunCatalogSyncAsync(scope, progress, ct);

                // 3. Bajar rutas del día
                await PullRoutesAsync(scope, progress, ct);

                progress?.Report("Sincronización finalizada");
            }
            finally
            {
                await RefreshPendingCountAsync();
                SetSyncing(false);
            }
        }

        private async Task RunCatalogSyncAsync(IServiceScope scope, IProgress<string>? progress, CancellationToken ct)
        {
            var catalogSync = scope.ServiceProvider.GetRequiredService<ICatalogSyncService>();
            var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

            progress?.Report("Sincronizando clientes...");
            var clientes = await catalogSync.SyncClientesAsync(ct);
            progress?.Report(clientes.Success ? $"Clientes: {clientes.RecordCount}" : "Clientes: error");

            progress?.Report("Sincronizando gestores...");
            var gestores = await catalogSync.SyncGestoresAsync(ct);
            progress?.Report(gestores.Success ? $"Gestores: {gestores.RecordCount}" : "Gestores: error");

            progress?.Report("Sincronizando parámetros...");
            var parametros = await catalogSync.SyncParametrosAsync(ct);
            progress?.Report(parametros.Success ? $"Parámetros: {parametros.RecordCount}" : "Parámetros: error");

            progress?.Report("Sincronizando tipos de cambio...");
            var tiposCambio = await catalogSync.SyncTiposCambioAsync(ct);
            progress?.Report(tiposCambio.Success ? $"Tipos de cambio: {tiposCambio.RecordCount}" : "Tipos de cambio: error");

            progress?.Report("Sincronizando permisos...");
            var permisos = await catalogSync.SyncPermisosAsync(ct);
            progress?.Report(permisos.Success ? $"Permisos: {permisos.RecordCount}" : "Permisos: error");
        }

        private async Task PullRoutesAsync(IServiceScope scope, IProgress<string>? progress, CancellationToken ct)
        {
            var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
            var user = await auth.GetCurrentUserAsync();
            if (user is null)
            {
                progress?.Report("No se pudo identificar al usuario");
                return;
            }

            progress?.Report("Descargando rutas del día...");
            var operaciones = scope.ServiceProvider.GetRequiredService<IOperacionSyncService>();
            var result = await operaciones.DescargarRutasDelDiaAsync(user.UserId.ToString(), ct);
            progress?.Report(result.Success ? $"Rutas descargadas: {result.Descargadas}" : "Rutas: error");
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
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error contando pendientes");
                PendingCount = 0;
            }
            RaiseStateChanged();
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
