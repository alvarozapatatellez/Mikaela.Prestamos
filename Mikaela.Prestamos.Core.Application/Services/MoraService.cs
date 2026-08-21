using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class MoraService : IMoraService
    {
        private readonly PrestamosDbContext _context;
        private readonly INotificacionService _notificacionService;

        public MoraService(PrestamosDbContext context, INotificacionService notificacionService)
        {
            _context = context;
            _notificacionService = notificacionService;
        }

        public async Task<int> VerificarMoraAsync(CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            const int defaultGrace = 3;

            var estadosCuota = await _context.EstadosCuota
                .IgnoreQueryFilters()
                .Where(e => e.Nombre == "Pagada" || e.Nombre == "Vencida")
                .ToListAsync(cancellationToken);

            var pagadaIdsPorTenant = estadosCuota
                .Where(e => e.Nombre == "Pagada")
                .GroupBy(e => e.TenantId)
                .ToDictionary(g => g.Key, g => g.First().Id);
            var vencidaIdsPorTenant = estadosCuota
                .Where(e => e.Nombre == "Vencida")
                .GroupBy(e => e.TenantId)
                .ToDictionary(g => g.Key, g => g.First().Id);

            if (vencidaIdsPorTenant.Count == 0) return 0;

            var estadosTerminales = new[] { "Pagado", "Cancelado", "Castigado", "Refinanciado" };
            var terminalIdsPorTenant = (await _context.EstadosPrestamo
                .IgnoreQueryFilters()
                .Where(e => estadosTerminales.Contains(e.Nombre))
                .ToListAsync(cancellationToken))
                .GroupBy(e => e.TenantId)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Id).ToHashSet());

            var cuotasVencidas = await _context.PlanesPago
                .IgnoreQueryFilters()
                .Include(p => p.Prestamo).ThenInclude(p => p.Cliente)
                .Where(p => p.FechaVencimiento < now)
                .ToListAsync(cancellationToken);

            if (cuotasVencidas.Count == 0) return 0;

            var grupos = cuotasVencidas
                .Where(p =>
                    p.Prestamo is not null
                    && pagadaIdsPorTenant.TryGetValue(p.Prestamo.TenantId, out var pagadaId)
                    && p.EstadoCuotaId != pagadaId
                    && (!terminalIdsPorTenant.TryGetValue(p.Prestamo.TenantId, out var terminalIds) || !terminalIds.Contains(p.Prestamo.EstadoId)))
                .GroupBy(p => new { TenantId = p.Prestamo.TenantId, ClasificacionId = p.Prestamo.Cliente.ClasificacionId })
                .ToList();

            if (grupos.Count == 0) return 0;

            var prestamoIdsAActualizar = new HashSet<Guid>();
            var cuotasANotificar = new List<(Guid PrestamoId, Guid TenantId, string Codigo, string ClienteNombre, int NumeroCuota, DateTime FechaVencimiento)>();

            foreach (var grupo in grupos)
            {
                var tenantId = grupo.Key.TenantId;
                var clasificacionId = grupo.Key.ClasificacionId;
                var graceDays = await ObtenerDiasGraciaAsync(tenantId, clasificacionId, defaultGrace, cancellationToken);
                var vencidaId = vencidaIdsPorTenant.GetValueOrDefault(tenantId);
                if (vencidaId == Guid.Empty) continue;

                foreach (var cuota in grupo)
                {
                    if (cuota.FechaVencimiento.AddDays(graceDays) >= now) continue;
                    cuota.EstadoCuotaId = vencidaId;
                    prestamoIdsAActualizar.Add(cuota.PrestamoId);

                    cuotasANotificar.Add((
                        cuota.PrestamoId,
                        cuota.Prestamo.TenantId,
                        cuota.Prestamo.Codigo,
                        cuota.Prestamo.Cliente?.NombreCompleto ?? "N/A",
                        cuota.NumeroCuota,
                        cuota.FechaVencimiento
                    ));
                }
            }

            if (prestamoIdsAActualizar.Count == 0) return 0;

            var moraIdsPorTenant = (await _context.EstadosPrestamo
                .IgnoreQueryFilters()
                .Where(e => e.Nombre == "Mora")
                .ToListAsync(cancellationToken))
                .GroupBy(e => e.TenantId)
                .ToDictionary(g => g.Key, g => g.First().Id);

            var enMoraIdsPorTenant = (await _context.EstadosGestionCobranza
                .IgnoreQueryFilters()
                .Where(e => e.Nombre == "EnMora")
                .ToListAsync(cancellationToken))
                .GroupBy(e => e.TenantId)
                .ToDictionary(g => g.Key, g => g.First().Id);

            if (moraIdsPorTenant.Count == 0 || enMoraIdsPorTenant.Count == 0) return 0;

            var prestamos = await _context.Prestamos
                .IgnoreQueryFilters()
                .Include(p => p.GestionCobranza)
                .Where(p => prestamoIdsAActualizar.Contains(p.Id))
                .ToListAsync(cancellationToken);

            var contador = 0;

            foreach (var prestamo in prestamos)
            {
                var moraId = moraIdsPorTenant.GetValueOrDefault(prestamo.TenantId);
                if (moraId == Guid.Empty) continue;

                prestamo.EstadoId = moraId;
                prestamo.UpdatedAt = now;
                prestamo.UpdatedBy = "system-mora";

                if (prestamo.GestionCobranza is not null && enMoraIdsPorTenant.TryGetValue(prestamo.TenantId, out var enMoraId))
                {
                    prestamo.GestionCobranza.EstadoId = enMoraId;
                    prestamo.GestionCobranza.UpdatedAt = now;
                    prestamo.GestionCobranza.UpdatedBy = "system-mora";
                }

                contador++;
            }

            await _context.SaveChangesAsync(cancellationToken);

            if (cuotasANotificar.Count > 0)
            {
                var tenantIds = cuotasANotificar.Select(c => c.TenantId).Distinct().ToList();
                var destinatarios = await _context.GestoresCobranza
                    .IgnoreQueryFilters()
                    .Where(g => tenantIds.Contains(g.TenantId))
                    .Select(g => new { g.TenantId, g.AuthUserId })
                    .ToListAsync(cancellationToken);

                var supervisores = await _context.Supervisores
                    .IgnoreQueryFilters()
                    .Where(s => tenantIds.Contains(s.TenantId))
                    .Select(s => new { s.TenantId, s.AuthUserId })
                    .ToListAsync(cancellationToken);

                destinatarios.AddRange(supervisores);

                foreach (var c in cuotasANotificar)
                {
                    var usuariosDelTenant = destinatarios
                        .Where(d => d.TenantId == c.TenantId)
                        .Select(d => d.AuthUserId)
                        .Distinct();

                    foreach (var userId in usuariosDelTenant)
                    {
                        await _notificacionService.CrearAsync(
                            c.TenantId,
                            userId,
                            "CuotaVencida",
                            $"Cuota #{c.NumeroCuota} vencida",
                            $"La cuota #{c.NumeroCuota} del préstamo {c.Codigo} ({c.ClienteNombre}) está vencida desde {c.FechaVencimiento:dd/MM/yyyy}.",
                            c.PrestamoId.ToString(),
                            cancellationToken);
                    }
                }
            }

            return contador;
        }

        public async Task<List<CuotaProximaMoraDto>> ObtenerCuotasProximasMoraAsync(
            bool verTodas, IReadOnlyCollection<string> gestorIds, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            const int defaultGrace = 3;

            var estadosCuota = await _context.EstadosCuota
                .ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);
            var pagadaId = estadosCuota.GetValueOrDefault("Pagada");

            var estadosTerminales = new[] { "Pagado", "Cancelado", "Castigado", "Refinanciado" };
            var estadosPrestamo = await _context.EstadosPrestamo
                .Where(e => estadosTerminales.Contains(e.Nombre))
                .Select(e => e.Id)
                .ToListAsync(cancellationToken);

            var cuotasVencidas = await _context.PlanesPago
                .Include(p => p.Prestamo).ThenInclude(p => p.Cliente)
                .Where(p => p.EstadoCuotaId != pagadaId
                    && p.FechaVencimiento < now
                    && !estadosPrestamo.Contains(p.Prestamo.EstadoId)
                    && (verTodas || (p.Prestamo.GestorId != null && gestorIds.Contains(p.Prestamo.GestorId))))
                .ToListAsync(cancellationToken);

            if (cuotasVencidas.Count == 0) return [];

            var grupos = cuotasVencidas
                .GroupBy(p => new { p.Prestamo.TenantId, ClasificacionId = p.Prestamo.Cliente.ClasificacionId })
                .ToList();

            var gestorNombres = await _context.GestoresCobranza
                .Select(g => new { g.AuthUserId, g.NombreCompleto })
                .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, cancellationToken);

            var resultado = new List<CuotaProximaMoraDto>();

            foreach (var grupo in grupos)
            {
                var tenantId = grupo.Key.TenantId;
                var clasificacionId = grupo.Key.ClasificacionId;
                var graceDays = await ObtenerDiasGraciaAsync(tenantId, clasificacionId, defaultGrace, cancellationToken);

                foreach (var cuota in grupo)
                {
                    var fechaEntradaMora = cuota.FechaVencimiento.AddDays(graceDays);
                    if (fechaEntradaMora < now) continue;

                    var diasVencido = Math.Max(0, (int)(now - cuota.FechaVencimiento).TotalDays);

                    resultado.Add(new CuotaProximaMoraDto
                    {
                        PrestamoId = cuota.PrestamoId,
                        PrestamoCodigo = cuota.Prestamo.Codigo,
                        Cliente = cuota.Prestamo.Cliente.NombreCompleto,
                        Gestor = cuota.Prestamo.GestorId is not null && gestorNombres.TryGetValue(cuota.Prestamo.GestorId, out var gestor) ? gestor : cuota.Prestamo.GestorId ?? string.Empty,
                        NumeroCuota = cuota.NumeroCuota,
                        MontoCuota = cuota.MontoCuota,
                        FechaVencimiento = cuota.FechaVencimiento,
                        DiasVencido = diasVencido,
                        DiasParaMora = Math.Max(0, (int)Math.Ceiling((fechaEntradaMora - now).TotalDays)),
                        FechaEntradaMora = fechaEntradaMora
                    });
                }
            }

            return resultado
                .OrderBy(c => c.FechaEntradaMora)
                .ThenBy(c => c.PrestamoCodigo)
                .ThenBy(c => c.NumeroCuota)
                .ToList();
        }

        private async Task<int> ObtenerDiasGraciaAsync(Guid tenantId, Guid? clasificacionId, int defaultGrace, CancellationToken cancellationToken)
        {
            if (clasificacionId.HasValue)
            {
                var regla = await _context.ReglasNegocioClasificacion
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(r =>
                        r.TenantId == tenantId
                        && r.ClasificacionId == clasificacionId.Value
                        && r.Categoria == "Prestamo"
                        && r.Clave == "DiasGraciaMora",
                        cancellationToken);

                if (regla is not null && int.TryParse(regla.Valor, out var grace))
                    return grace;
            }

            var param = await _context.ParametrosGenerales
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p =>
                    p.TenantId == tenantId
                    && p.Clave == "Prestamo.DiasGraciaMora",
                    cancellationToken);

            if (param is not null && int.TryParse(param.Valor, out var graceFromParam))
                return graceFromParam;

            return defaultGrace;
        }
    }
}
