using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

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
            while (!stoppingToken.IsCancellationRequested)
            {
                var intervalMinutes = await GetIntervalMinutesAsync();
                _logger.LogInformation(
                    "MoraBackgroundService ejecutando ciclo. Intervalo: {Minutes} minutos", intervalMinutes);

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

        private async Task<int> GetIntervalMinutesAsync()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<PrestamosDbContext>();
                var param = await context.ParametrosGenerales
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(p => p.Clave == "Mora.IntervaloMinutos");

                if (param is not null && int.TryParse(param.Valor, out var minutes) && minutes >= 1 && minutes <= 1440)
                    return minutes;
            }
            catch
            {
                // Si hay error leyendo la BD, usar fallback
            }

            var envValue = Environment.GetEnvironmentVariable("MORA_INTERVALO_MINUTOS");
            if (int.TryParse(envValue, out var envMinutes) && envMinutes >= 1 && envMinutes <= 1440)
                return envMinutes;

            return 5;
        }
    }
}
