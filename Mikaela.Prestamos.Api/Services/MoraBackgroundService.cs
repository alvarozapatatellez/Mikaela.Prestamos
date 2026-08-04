using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Api.Services
{
    public class MoraBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<MoraBackgroundService> _logger;

        public MoraBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<MoraBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var intervalMinutes = GetIntervalMinutes();
            _logger.LogInformation(
                "MoraBackgroundService iniciado. Intervalo: {Minutes} minutos", intervalMinutes);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await RunAsync(stoppingToken);
                    await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error en MoraBackgroundService");
                    await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), stoppingToken);
                }
            }
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IMoraService>();
            var notificaciones = scope.ServiceProvider.GetRequiredService<INotificacionService>();
            var enMora = await service.VerificarMoraAsync(cancellationToken);
            var notificacionesCreadas = await notificaciones.GenerarNotificacionesMoraAsync(cancellationToken);
            if (enMora > 0)
                _logger.LogInformation("{Count} préstamos marcados en mora automáticamente", enMora);
            if (notificacionesCreadas > 0)
                _logger.LogInformation("{Count} notificaciones de mora creadas", notificacionesCreadas);
        }

        private static int GetIntervalMinutes()
        {
            var value = Environment.GetEnvironmentVariable("MORA_INTERVALO_MINUTOS");
            if (int.TryParse(value, out var minutes) && minutes >= 5 && minutes <= 1440)
                return minutes;
            return 60;
        }
    }
}
