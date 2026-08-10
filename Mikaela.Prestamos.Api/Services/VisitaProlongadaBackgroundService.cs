using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Api.Services
{
    public class VisitaProlongadaBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<VisitaProlongadaBackgroundService> _logger;
        private readonly Dictionary<(Guid TenantId, Guid VisitaId), DateTime> _ultimaAlerta = [];

        public VisitaProlongadaBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<VisitaProlongadaBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("VisitaProlongadaBackgroundService iniciado");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var tenantIds = await ObtenerTenantIdsAsync(stoppingToken);

                    foreach (var tenantId in tenantIds)
                    {
                        using var scope = _serviceProvider.CreateScope();
                        await ProcesarTenantAsync(scope, tenantId, stoppingToken);
                    }

                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error en VisitaProlongadaBackgroundService");
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }
        }

        private async Task ProcesarTenantAsync(IServiceScope scope, Guid tenantId, CancellationToken stoppingToken)
        {
            scope.ServiceProvider.GetRequiredService<ITenantContext>().SetTenantId(tenantId);
            var db = scope.ServiceProvider.GetRequiredService<PrestamosDbContext>();
            var geocerca = scope.ServiceProvider.GetRequiredService<IGeocercaService>();
            var publisher = scope.ServiceProvider.GetRequiredService<IVisitaEventoPublisher>();

            var tiempoMinimo = await geocerca.ObtenerTiempoMinimoVisitaMinutosAsync(tenantId, stoppingToken);
            var estadoEnCurso = await db.EstadosAgenda.FirstOrDefaultAsync(e => e.Nombre == "EnCurso", stoppingToken);
            if (estadoEnCurso is null)
                return;

            var ahoraUtc = DateTime.UtcNow;

            var visitas = await db.AgendasGestion
                .Include(a => a.GestionCobranza)
                    .ThenInclude(g => g!.Prestamo)
                        .ThenInclude(p => p.Cliente)
                .Where(a => a.EstadoAgendaId == estadoEnCurso.Id && a.FechaInicio != null)
                .ToListAsync(stoppingToken);

            var gestorIds = visitas.Select(v => v.GestorId).Distinct().ToList();
            var gestorNombres = await db.GestoresCobranza
                .Where(g => gestorIds.Contains(g.AuthUserId))
                .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, stoppingToken);

            var enCursoKeys = new HashSet<(Guid, Guid)>();
            foreach (var visita in visitas)
            {
                var key = (tenantId, visita.Id);
                enCursoKeys.Add(key);

                var duracionMinutos = (ahoraUtc - visita.FechaInicio!.Value).TotalMinutes;
                if (duracionMinutos <= tiempoMinimo)
                    continue;

                if (_ultimaAlerta.TryGetValue(key, out var ultima) && (ahoraUtc - ultima).TotalMinutes < 5)
                    continue;

                _ultimaAlerta[key] = ahoraUtc;

                var clienteNombre = visita.GestionCobranza?.Prestamo?.Cliente?.NombreCompleto ?? string.Empty;
                var gestorNombre = gestorNombres.GetValueOrDefault(visita.GestorId) ?? visita.GestorId;

                try
                {
                    await publisher.AlertaVisitaProlongadaAsync(tenantId, new AlertaTorreDto
                    {
                        Tipo = "Prolongada",
                        Severidad = "error",
                        Mensaje = $"La visita a {clienteNombre} lleva más de {tiempoMinimo} minutos.",
                        VisitaId = visita.Id,
                        RutaId = visita.RutaVisitaId ?? Guid.Empty,
                        GestorId = visita.GestorId,
                        GestorNombre = gestorNombre,
                        ClienteNombre = clienteNombre,
                        Fecha = ahoraUtc,
                        Latitud = visita.UbicacionInicio?.Y,
                        Longitud = visita.UbicacionInicio?.X,
                    }, stoppingToken);

                    _logger.LogInformation("Alerta visita prolongada: visita {VisitaId} ({Duracion:N1} min) tenant {TenantId}", visita.Id, duracionMinutos, tenantId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error publicando alerta prolongada de visita {VisitaId}", visita.Id);
                }
            }

            var obsoletas = _ultimaAlerta.Keys.Where(k => !enCursoKeys.Contains(k)).ToList();
            foreach (var k in obsoletas)
                _ultimaAlerta.Remove(k);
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
    }
}
