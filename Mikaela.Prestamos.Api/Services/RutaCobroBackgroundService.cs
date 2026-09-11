using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Api.Services
{
    public class RutaCobroBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<RutaCobroBackgroundService> _logger;

        public RutaCobroBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<RutaCobroBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("RutaCobroBackgroundService iniciado");
            var ultimaGeneracion = new Dictionary<Guid, DateOnly>();

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var tenantIds = await ObtenerTenantIdsAsync(stoppingToken);

                    foreach (var tenantId in tenantIds)
                    {
                        using var scope = _serviceProvider.CreateScope();
                        var generador = scope.ServiceProvider.GetRequiredService<IGeneradorRutasCobroService>();
                        var zonaHoraria = scope.ServiceProvider.GetRequiredService<IZonaHorariaService>();

                        var ahoraLocal = await zonaHoraria.ObtenerAhoraLocalAsync(tenantId, stoppingToken);
                        var horaGeneracion = ParseHora(await generador.ObtenerHoraGeneracionAsync(tenantId, stoppingToken));

                        var hoy = DateOnly.FromDateTime(ahoraLocal);
                        if (ultimaGeneracion.TryGetValue(tenantId, out var ultima) && ultima == hoy) continue;

                        // Esperar a la hora de generación del día (configurable, por defecto 01:00) para crear
                        // la ruta de cobro del MISMO día: así el gestor ve la jornada actual desde la madrugada.
                        if (ahoraLocal.TimeOfDay < horaGeneracion) continue;

                        var fecha = hoy;
                        try
                        {
                            var cerradas = await generador.CerrarRutasVencidasAsync(tenantId, fecha, "system-rutacobro", stoppingToken);
                            if (cerradas > 0)
                                _logger.LogInformation("RutaCobroBackgroundService: {Count} rutas vencidas cerradas para tenant {TenantId}", cerradas, tenantId);

                            var rutas = await generador.GenerarAsync(tenantId, fecha, "system-rutacobro", stoppingToken);
                            if (rutas.Count > 0)
                            {
                                _logger.LogInformation("RutaCobroBackgroundService: {Count} rutas generadas para tenant {TenantId} y fecha {Fecha}", rutas.Count, tenantId, fecha);

                                var notificaciones = scope.ServiceProvider.GetRequiredService<INotificacionService>();
                                foreach (var ruta in rutas)
                                {
                                    if (string.IsNullOrEmpty(ruta.GestorId)) continue;
                                    await notificaciones.CrearAsync(
                                        tenantId,
                                        ruta.GestorId,
                                        "RutaCobroGenerada",
                                        "Ruta de cobro disponible",
                                        $"Tu ruta de cobro \"{ruta.Nombre}\" del {fecha:dd/MM/yyyy} está lista.",
                                        ruta.Id.ToString(),
                                        stoppingToken);
                                }
                            }
                        }
                        catch (InvalidOperationException ex)
                        {
                            _logger.LogInformation("RutaCobroBackgroundService: sin rutas para tenant {TenantId}: {Message}", tenantId, ex.Message);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "RutaCobroBackgroundService: error generando rutas para tenant {TenantId}", tenantId);
                        }

                        ultimaGeneracion[tenantId] = hoy;
                    }

                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error en RutaCobroBackgroundService");
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }
        }

        private async Task<List<Guid>> ObtenerTenantIdsAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<PrestamosDbContext>();
            return await context.PlanesPago
                .IgnoreQueryFilters()
                .Select(p => p.TenantId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        private static TimeSpan ParseHora(string valor)
        {
            var env = Environment.GetEnvironmentVariable("RUTA_COBRO_HORA_GENERACION");
            if (TimeSpan.TryParse(env, out var desdeEnv))
                return desdeEnv;
            if (TimeSpan.TryParse(valor, out var hora))
                return hora;
            return new TimeSpan(22, 0, 0);
        }
    }
}
