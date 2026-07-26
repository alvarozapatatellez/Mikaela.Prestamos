using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Api.Services
{
    public class SolicitudVencimientoBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<SolicitudVencimientoBackgroundService> _logger;

        public SolicitudVencimientoBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<SolicitudVencimientoBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var intervalMinutes = GetIntervalMinutes();
            _logger.LogInformation(
                "SolicitudVencimientoBackgroundService iniciado. Intervalo: {Minutes} minutos", intervalMinutes);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), stoppingToken);
                    await RunAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error en SolicitudVencimientoBackgroundService");
                    await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), stoppingToken);
                }
            }
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ISolicitudVencimientoService>();
            var vencidas = await service.VerificarYVencerSolicitudesAsync(cancellationToken);
            if (vencidas > 0)
                _logger.LogInformation("Vencidas {Count} solicitudes automáticamente", vencidas);
        }

        private static int GetIntervalMinutes()
        {
            var value = Environment.GetEnvironmentVariable("VENCIMIENTO_INTERVALO_MINUTOS");
            if (int.TryParse(value, out var minutes) && minutes >= 5 && minutes <= 1440)
                return minutes;
            return 10;
        }
    }
}
