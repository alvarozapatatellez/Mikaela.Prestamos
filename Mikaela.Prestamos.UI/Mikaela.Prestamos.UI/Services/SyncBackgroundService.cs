using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Intenta sincronizar cambios pendientes cada 15 minutos.
    /// La reconexión a internet la maneja MauiOfflineSyncService.
    /// </summary>
    public class SyncBackgroundService : IHostedService, IDisposable
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<SyncBackgroundService> _logger;
        private Timer? _timer;

        public SyncBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<SyncBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _timer = new Timer(
                async _ => await TrySyncAsync(),
                null,
                TimeSpan.FromMinutes(1),
                TimeSpan.FromMinutes(15));
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _timer?.Change(Timeout.Infinite, 0);
            return Task.CompletedTask;
        }

        private async Task TrySyncAsync()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var sync = scope.ServiceProvider.GetRequiredService<IOfflineSyncService>();
                await sync.RunSyncAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en sync background");
            }
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }
    }
}
