using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class IndicadoresService : IIndicadoresService
    {
        private const string FmtDecimal = "decimal";
        private const string FmtEntero = "entero";
        private const string FmtPorcentaje = "porcentaje";

        private readonly PrestamosDbContext _db;
        private readonly IZonaHorariaService _zonaHoraria;

        public IndicadoresService(PrestamosDbContext db, IZonaHorariaService zonaHoraria)
        {
            _db = db;
            _zonaHoraria = zonaHoraria;
        }

        private sealed record ItemPrestamo(
            Guid Id, string GestorId, Guid EstadoId, decimal SaldoPendiente,
            Guid? PrestamoAnteriorId, Guid ClienteId, int Ciclo = 1);

        private sealed record ItemCuotaVencida(Guid PrestamoId, decimal MontoCuota);

        public async Task<IndicadoresPorGestorDto> GetIndicadoresPorGestorAsync(
            Guid tenantId, DateOnly? fechaDesde, DateOnly? fechaHasta,
            CancellationToken cancellationToken = default)
        {
            var dto = new IndicadoresPorGestorDto { FechaDesde = fechaDesde, FechaHasta = fechaHasta };

            var gestores = await _db.GestoresCobranza
                .IgnoreQueryFilters()
                .Where(g => g.TenantId == tenantId)
                .OrderBy(g => g.NombreCompleto)
                .Select(g => new ColumnaGestorDto { AuthUserId = g.AuthUserId, NombreCompleto = g.NombreCompleto })
                .ToListAsync(cancellationToken);

            dto.Gestores = gestores;
            var gestorIds = gestores.Select(g => g.AuthUserId).ToHashSet();

            var estadosPrestamo = await _db.EstadosPrestamo
                .ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);
            var estadosCuota = await _db.EstadosCuota
                .ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);
            var estadosSolicitud = await _db.EstadosSolicitud
                .ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);

            var activoId = estadosPrestamo["Activo"];
            var moraId = estadosPrestamo["Mora"];
            var pagadoId = estadosPrestamo.GetValueOrDefault("Pagado");
            var canceladoPrestamoId = estadosPrestamo.GetValueOrDefault("Cancelado");
            var vencidaId = estadosCuota["Vencida"];
            var pendienteId = estadosCuota["Pendiente"];
            var rechazadoId = estadosSolicitud.GetValueOrDefault("Rechazado");
            var canceladoSolicitudId = estadosSolicitud.GetValueOrDefault("Cancelado");

            var activoOMora = new[] { activoId, moraId };

            var todosLosPrestamos = await _db.Prestamos
                .Where(p => !string.IsNullOrEmpty(p.GestorId))
                .Select(p => new ItemPrestamo(p.Id, p.GestorId!, p.EstadoId, p.SaldoPendiente, p.PrestamoAnteriorId, p.ClienteId))
                .ToListAsync(cancellationToken);

            var lookup = todosLosPrestamos.ToDictionary(p => p.Id);
            var cicloCache = new Dictionary<Guid, int>();

            var prestamosRaw = todosLosPrestamos
                .Where(p => activoOMora.Contains(p.EstadoId))
                .Select(p =>
                {
                    var ciclo = CalcularCiclo(p.Id, lookup, cicloCache);
                    return p with { Ciclo = ciclo };
                })
                .ToList();

            var prestamosConMora = prestamosRaw.Where(p => p.EstadoId == moraId).ToList();
            var prestamosActivos = prestamosRaw.Where(p => p.EstadoId == activoId).ToList();

            var prestamosActivosIds = prestamosActivos.Select(p => p.Id).ToHashSet();
            var cuotasVencidasRaw = await _db.PlanesPago
                .Where(c => c.EstadoCuotaId == vencidaId && prestamosActivosIds.Contains(c.PrestamoId))
                .Select(c => new ItemCuotaVencida(c.PrestamoId, c.MontoCuota))
                .ToListAsync(cancellationToken);

            var prestamosConCuotasVencidas = cuotasVencidasRaw
                .Select(c => c.PrestamoId).Distinct().ToHashSet();

            var saldoCartera = AgruparDecimal(prestamosRaw, p => p.SaldoPendiente, gestorIds);
            var clientesActivos = AgruparDistinct(prestamosRaw, p => p.ClienteId, gestorIds);

            var clientesVigentesRaw = prestamosActivos
                .Where(p => !prestamosConCuotasVencidas.Contains(p.Id)).ToList();
            var clientesVigentes = AgruparDistinct(clientesVigentesRaw, p => p.ClienteId, gestorIds);

            var totalClientesMora = AgruparDistinct(prestamosConMora, p => p.ClienteId, gestorIds);

            var moraCorriente = CuotasVencidasPorGestor(cuotasVencidasRaw, prestamosActivos, gestorIds);
            var saldosVencidos = AgruparDecimal(prestamosConMora, p => p.SaldoPendiente, gestorIds);

            var totalReprestamos = AgruparCount(prestamosRaw.Where(p => p.PrestamoAnteriorId.HasValue), gestorIds);
            var creditosVencidos = AgruparCount(prestamosConMora, gestorIds);

            var ciclo1 = AgruparDistinct(prestamosRaw.Where(p => p.Ciclo == 1), p => p.ClienteId, gestorIds);
            var ciclo2 = AgruparDistinct(prestamosRaw.Where(p => p.Ciclo == 2), p => p.ClienteId, gestorIds);
            var ciclo3 = AgruparDistinct(prestamosRaw.Where(p => p.Ciclo >= 3), p => p.ClienteId, gestorIds);

            var tz = await _zonaHoraria.ObtenerZonaHorariaAsync(cancellationToken: cancellationToken);
            var ahoraLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            var hoyLocal = DateOnly.FromDateTime(ahoraLocal);

            DateTime? rangoInicioUtc = null, rangoFinUtc = null;
            if (fechaDesde.HasValue || fechaHasta.HasValue)
            {
                var desde = fechaDesde ?? hoyLocal;
                var hasta = fechaHasta ?? hoyLocal;
                rangoInicioUtc = TimeZoneInfo.ConvertTimeToUtc(
                    desde.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), tz);
                rangoFinUtc = TimeZoneInfo.ConvertTimeToUtc(
                    hasta.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc), tz);
            }

            var (creditosCancelados, creditosDescartados, montoDescartados) =
                await CalcularIndicadoresPeriodoAsync(gestorIds, pagadoId, canceladoPrestamoId,
                    rechazadoId, canceladoSolicitudId,
                    tz, hoyLocal, rangoInicioUtc, rangoFinUtc, cancellationToken);

            var filas = new List<IndicadorFilaDto>();
            Agregar(filas, "saldo_cartera", "Saldo de Cartera", FmtDecimal, saldoCartera, gestorIds);
            Agregar(filas, "clientes_activos", "Nro. Clientes Activos", FmtEntero, clientesActivos, gestorIds);
            Agregar(filas, "clientes_vigentes", "Nro. Clientes Vigentes", FmtEntero, clientesVigentes, gestorIds);
            Agregar(filas, "total_cliente_mora", "Total Cliente Mora", FmtEntero, totalClientesMora, gestorIds);
            Agregar(filas, "mora_corriente", "Mora Corriente", FmtDecimal, moraCorriente, gestorIds);
            Agregar(filas, "pct_mora_corriente", "% Mora Corriente", FmtPorcentaje, Pct(moraCorriente, saldoCartera), gestorIds);
            Agregar(filas, "saldos_vencidos", "Saldos Vencidos", FmtDecimal, saldosVencidos, gestorIds);
            Agregar(filas, "pct_vencidos", "% Vencidos", FmtPorcentaje, Pct(saldosVencidos, saldoCartera), gestorIds);

            Agregar(filas, "clientes_ciclo_1", "Clientes Ciclo 1 (Préstamo Nuevo)", FmtEntero, ciclo1, gestorIds);
            Agregar(filas, "clientes_ciclo_2", "Clientes Ciclo 2 (Représtamo)", FmtEntero, ciclo2, gestorIds);
            Agregar(filas, "clientes_ciclo_3_plus", "Clientes Ciclo 3+", FmtEntero, ciclo3, gestorIds);
            Agregar(filas, "total_represtamos", "Total Represtamos", FmtEntero, totalReprestamos, gestorIds);
            Agregar(filas, "creditos_vencidos", "Créditos Vencidos", FmtEntero, creditosVencidos, gestorIds);
            Agregar(filas, "creditos_cancelados", "Créditos Cancelados", FmtEntero, creditosCancelados, gestorIds);
            Agregar(filas, "creditos_descartados", "Créditos Descartados", FmtEntero, creditosDescartados, gestorIds);
            Agregar(filas, "monto_descartados", "Montos de Créditos Descartados", FmtDecimal, montoDescartados, gestorIds);

            dto.Filas = filas;
            return dto;
        }

        private static int CalcularCiclo(Guid prestamoId, Dictionary<Guid, ItemPrestamo> lookup, Dictionary<Guid, int> cache)
        {
            if (cache.TryGetValue(prestamoId, out var cached)) return cached;

            var visited = new HashSet<Guid>();
            var current = prestamoId;
            int depth = 1;

            while (current != Guid.Empty && lookup.TryGetValue(current, out var item))
            {
                if (!visited.Add(current)) break;
                if (item.PrestamoAnteriorId.HasValue && item.PrestamoAnteriorId != current)
                {
                    depth++;
                    current = item.PrestamoAnteriorId.Value;
                }
                else break;
            }

            cache[prestamoId] = depth;
            return depth;
        }

        private async Task<(Dictionary<string, decimal>, Dictionary<string, decimal>, Dictionary<string, decimal>)>
            CalcularIndicadoresPeriodoAsync(
                HashSet<string> gestorIds,
                Guid pagadoId, Guid canceladoPrestamoId,
                Guid rechazadoId, Guid canceladoSolicitudId,
                TimeZoneInfo tz, DateOnly hoyLocal,
                DateTime? inicio, DateTime? fin,
                CancellationToken ct)
        {
            var cc = Enteros(gestorIds);
            var cd = Enteros(gestorIds); var md = Enteros(gestorIds);

            if (!inicio.HasValue || !fin.HasValue) return (cc, cd, md);

            var desde = inicio.Value; var hasta = fin.Value;

            if (pagadoId != Guid.Empty || canceladoPrestamoId != Guid.Empty)
            {
                var canceladosList = await _db.Prestamos
                    .Where(p => (p.EstadoId == pagadoId || p.EstadoId == canceladoPrestamoId)
                        && p.UpdatedAt >= desde && p.UpdatedAt <= hasta
                        && !string.IsNullOrEmpty(p.GestorId))
                    .GroupBy(p => p.GestorId!)
                    .Select(g => new { g.Key, Cnt = g.Count() })
                    .ToListAsync(ct);
                foreach (var c in canceladosList)
                    if (gestorIds.Contains(c.Key)) cc[c.Key] = c.Cnt;
            }

            var descartados = await _db.SolicitudesCredito
                .Where(s => (s.EstadoId == rechazadoId || s.EstadoId == canceladoSolicitudId)
                    && s.CreatedAt >= desde && s.CreatedAt <= hasta
                    && !string.IsNullOrEmpty(s.GestorId))
                .GroupBy(s => s.GestorId!)
                .Select(g => new { g.Key, Cnt = g.Count(), Monto = g.Sum(x => x.MontoSolicitado) })
                .ToListAsync(ct);
            foreach (var c in descartados)
            {
                if (gestorIds.Contains(c.Key)) cd[c.Key] = c.Cnt;
                if (gestorIds.Contains(c.Key)) md[c.Key] = c.Monto;
            }

            return (cc, cd, md);
        }

        private static Dictionary<string, decimal> AgruparDecimal(
            IEnumerable<ItemPrestamo> items, Func<ItemPrestamo, decimal> selector, HashSet<string> gestorIds)
        {
            var dict = items.GroupBy(p => p.GestorId)
                .ToDictionary(g => g.Key, g => g.Sum(selector));
            foreach (var g in gestorIds) dict.TryAdd(g, 0);
            return dict;
        }

        private static Dictionary<string, decimal> AgruparDistinct(
            IEnumerable<ItemPrestamo> items, Func<ItemPrestamo, Guid> selector, HashSet<string> gestorIds)
        {
            var dict = items.GroupBy(p => p.GestorId)
                .ToDictionary(g => g.Key, g => (decimal)g.Select(selector).Distinct().Count());
            foreach (var g in gestorIds) dict.TryAdd(g, 0);
            return dict;
        }

        private static Dictionary<string, decimal> AgruparCount(
            IEnumerable<ItemPrestamo> items, HashSet<string> gestorIds)
        {
            var dict = items.GroupBy(p => p.GestorId)
                .ToDictionary(g => g.Key, g => (decimal)g.Count());
            foreach (var g in gestorIds) dict.TryAdd(g, 0);
            return dict;
        }

        private static Dictionary<string, decimal> CuotasVencidasPorGestor(
            List<ItemCuotaVencida> cuotasVencidas, List<ItemPrestamo> prestamosActivos, HashSet<string> gestorIds)
        {
            var prestamoGestor = prestamosActivos.ToDictionary(p => p.Id, p => p.GestorId);
            var dict = new Dictionary<string, decimal>();
            foreach (var g in gestorIds) dict[g] = 0;
            foreach (var c in cuotasVencidas)
            {
                if (prestamoGestor.TryGetValue(c.PrestamoId, out var gestorId))
                    dict[gestorId] = dict.TryGetValue(gestorId, out var v) ? v + c.MontoCuota : c.MontoCuota;
            }
            return dict;
        }

        private static Dictionary<string, decimal> Pct(Dictionary<string, decimal> num, Dictionary<string, decimal> den)
        {
            var result = new Dictionary<string, decimal>();
            foreach (var kv in num)
            {
                var d = den.TryGetValue(kv.Key, out var val) ? val : 0;
                result[kv.Key] = d > 0 ? Math.Round(kv.Value / d * 100, 2) : 0;
            }
            return result;
        }

        private static Dictionary<string, decimal> Enteros(HashSet<string> gestorIds)
        {
            var d = new Dictionary<string, decimal>();
            foreach (var g in gestorIds) d[g] = 0;
            return d;
        }

        private static void Agregar(List<IndicadorFilaDto> filas, string key, string nombre, string formato,
            Dictionary<string, decimal> valores, HashSet<string> gestorIds)
        {
            filas.Add(new IndicadorFilaDto
            {
                Key = key,
                Nombre = nombre,
                Formato = formato,
                Valores = new Dictionary<string, decimal>(valores),
                Total = gestorIds.Sum(g => valores.TryGetValue(g, out var v) ? v : 0),
            });
        }
    }
}
