using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class CarteraReportesService : ICarteraReportesService
    {
        private readonly PrestamosDbContext _db;
        private readonly IZonaHorariaService _zonaHoraria;

        public CarteraReportesService(PrestamosDbContext db, IZonaHorariaService zonaHoraria)
        {
            _db = db;
            _zonaHoraria = zonaHoraria;
        }

        public async Task<List<CarteraPorEstadoDto>> GetCarteraPorEstadoAsync(CancellationToken cancellationToken = default)
        {
            var resultado = await _db.Prestamos
                .GroupBy(p => p.EstadoId)
                .Select(g => new { EstadoId = g.Key, Cantidad = g.Count(), Capital = g.Sum(p => p.MontoAprobado), Saldo = g.Sum(p => p.SaldoPendiente) })
                .ToListAsync(cancellationToken);

            var nombres = await _db.EstadosPrestamo.ToDictionaryAsync(e => e.Id, e => e.Nombre, cancellationToken);

            return resultado
                .Select(r => new CarteraPorEstadoDto
                {
                    Estado = nombres.GetValueOrDefault(r.EstadoId, "Desconocido"),
                    CantidadPrestamos = r.Cantidad,
                    Capital = r.Capital,
                    SaldoPendiente = r.Saldo
                })
                .OrderBy(x => x.Estado)
                .ToList();
        }

        public async Task<List<MoraRangoDto>> GetMoraPorRangosAsync(CancellationToken cancellationToken = default)
        {
            var tz = await _zonaHoraria.ObtenerZonaHorariaAsync(cancellationToken: cancellationToken);
            var hoyLocal = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));

            var pagadoId = (await _db.EstadosCuota.FirstOrDefaultAsync(e => e.Nombre == "Pagada", cancellationToken))?.Id;

            var cuotas = await _db.PlanesPago
                .Include(p => p.Prestamo)
                .Where(p => p.EstadoCuotaId != pagadoId)
                .Select(p => new { p.FechaVencimiento, p.MontoCuota, p.PrestamoId })
                .ToListAsync(cancellationToken);

            var rangosDef = new (string Nombre, int Desde, int? Hasta)[]
            {
                ("1 - 30 días",  1,  30),
                ("31 - 60 días", 31, 60),
                ("61 - 90 días", 61, 90),
                ("Más de 90 días", 91, null),
            };

            var resultado = new List<MoraRangoDto>();
            foreach (var (nombre, desde, hasta) in rangosDef)
            {
                var filtradas = cuotas.Where(c =>
                {
                    var diasVencido = (hoyLocal.DayNumber - DateOnly.FromDateTime(c.FechaVencimiento).DayNumber);
                    return diasVencido >= desde && (!hasta.HasValue || diasVencido <= hasta.Value);
                }).ToList();

                resultado.Add(new MoraRangoDto
                {
                    Rango = nombre,
                    DiasDesde = desde,
                    DiasHasta = hasta,
                    CantidadCuotas = filtradas.Count,
                    MontoCuotas = filtradas.Sum(f => f.MontoCuota),
                    CantidadPrestamos = filtradas.Select(f => f.PrestamoId).Distinct().Count()
                });
            }

            return resultado;
        }

        public async Task<List<DesembolsoPagoPeriodoDto>> GetDesembolsosVsPagosAsync(
            DateOnly? fechaDesde, DateOnly? fechaHasta, CancellationToken cancellationToken = default)
        {
            var tz = await _zonaHoraria.ObtenerZonaHorariaAsync(cancellationToken: cancellationToken);
            var hoyLocal = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));

            var desde = fechaDesde ?? hoyLocal;
            var hasta = fechaHasta ?? hoyLocal;

            var desdeUtc = TimeZoneInfo.ConvertTimeToUtc(desde.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), tz);
            var hastaUtc = TimeZoneInfo.ConvertTimeToUtc(hasta.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Unspecified), tz);

            var desembolsos = await _db.Prestamos
                .Where(p => p.FechaDesembolso >= desdeUtc && p.FechaDesembolso <= hastaUtc)
                .Select(p => new { p.FechaDesembolso, p.MontoAprobado })
                .ToListAsync(cancellationToken);

            var pagos = await _db.Pagos
                .Where(p => !p.Anulado && p.FechaPago >= desdeUtc && p.FechaPago <= hastaUtc)
                .Select(p => new { p.FechaPago, p.MontoPagado })
                .ToListAsync(cancellationToken);

            var meses = new List<(int Anio, int Mes)>();
            var f = desde;
            while (f <= hasta)
            {
                meses.Add((f.Year, f.Month));
                f = f.AddMonths(1);
            }

            var resultado = meses.Select(m => new DesembolsoPagoPeriodoDto
            {
                Anio = m.Anio,
                Mes = m.Mes,
                Periodo = $"{m.Anio:D4}-{m.Mes:D2}",
                Desembolsado = desembolsos
                    .Where(d => { var local = TimeZoneInfo.ConvertTimeFromUtc(d.FechaDesembolso, tz); return local.Year == m.Anio && local.Month == m.Mes; })
                    .Sum(d => d.MontoAprobado),
                CantidadDesembolsos = desembolsos
                    .Count(d => { var local = TimeZoneInfo.ConvertTimeFromUtc(d.FechaDesembolso, tz); return local.Year == m.Anio && local.Month == m.Mes; }),
                Recaudado = pagos
                    .Where(p => { var local = TimeZoneInfo.ConvertTimeFromUtc(p.FechaPago, tz); return local.Year == m.Anio && local.Month == m.Mes; })
                    .Sum(p => p.MontoPagado),
                CantidadPagos = pagos
                    .Count(p => { var local = TimeZoneInfo.ConvertTimeFromUtc(p.FechaPago, tz); return local.Year == m.Anio && local.Month == m.Mes; })
            }).ToList();

            return resultado;
        }

        public async Task<VencimientoCarteraReporteDto> GetVencimientoPorClientesAsync(CancellationToken cancellationToken = default)
        {
            var tz = await _zonaHoraria.ObtenerZonaHorariaAsync(cancellationToken: cancellationToken);
            var hoyLocal = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));

            var param = await _db.ParametrosGenerales.FirstOrDefaultAsync(p => p.Clave == "Reporte.VencimientoRangoDias", cancellationToken);
            var cutoffs = ParseRangos(param?.Valor);

            var rangosDef = BuildRangosDesdeCutoffs(cutoffs);
            var pagadoId = (await _db.EstadosCuota.FirstOrDefaultAsync(e => e.Nombre == "Pagada", cancellationToken))?.Id;

            var cuotas = await _db.PlanesPago
                .Include(p => p.Prestamo).ThenInclude(p => p!.Cliente)
                .Where(p => p.EstadoCuotaId != pagadoId)
                .Select(p => new { p.Prestamo!.ClienteId, ClienteNombre = p.Prestamo.Cliente.NombreCompleto, p.FechaVencimiento, p.MontoCuota, p.PrestamoId })
                .ToListAsync(cancellationToken);

            var prestamosPorCliente = await _db.Prestamos
                .GroupBy(p => new { p.ClienteId, Nombre = p.Cliente.NombreCompleto })
                .Select(g => new { g.Key.ClienteId, g.Key.Nombre, Saldo = g.Sum(p => p.SaldoPendiente) })
                .ToDictionaryAsync(x => x.ClienteId, x => (x.Nombre, x.Saldo), cancellationToken);

            var clientesDict = cuotas
                .GroupBy(c => c.ClienteId)
                .ToDictionary(
                    g => g.Key,
                    g =>
                    {
                        prestamosPorCliente.TryGetValue(g.Key, out var info);
                        return new VencimientoClienteDto
                        {
                            ClienteId = g.Key,
                            Cliente = info.Nombre ?? g.First().ClienteNombre,
                            SaldoPendiente = info.Saldo
                        };
                    });

            var porCliente = cuotas
                .GroupBy(c => c.ClienteId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var (clienteId, clienteCuotas) in porCliente)
            {
                var clienteDto = clientesDict[clienteId];
                clienteDto.Rangos = rangosDef.Select(r => new VencimientoRangoItemDto
                {
                    Clave = r.Clave,
                    Nombre = r.Nombre,
                    DiasDesde = r.DiasDesde,
                    DiasHasta = r.DiasHasta,
                    Monto = clienteCuotas.Where(c =>
                    {
                        var dias = hoyLocal.DayNumber - DateOnly.FromDateTime(c.FechaVencimiento).DayNumber;
                        return dias >= r.DiasDesde && (!r.DiasHasta.HasValue || dias <= r.DiasHasta.Value);
                    }).Sum(c => c.MontoCuota),
                    CantidadCuotas = clienteCuotas.Count(c =>
                    {
                        var dias = hoyLocal.DayNumber - DateOnly.FromDateTime(c.FechaVencimiento).DayNumber;
                        return dias >= r.DiasDesde && (!r.DiasHasta.HasValue || dias <= r.DiasHasta.Value);
                    })
                }).ToList();
            }

            return new VencimientoCarteraReporteDto
            {
                DefinicionRangos = rangosDef,
                Clientes = clientesDict.Values.OrderByDescending(c => c.SaldoPendiente).ToList()
            };
        }

        public async Task<List<RankingGestorDto>> GetRankingGestoresAsync(
            DateOnly? fechaDesde, DateOnly? fechaHasta, CancellationToken cancellationToken = default)
        {
            var tz = await _zonaHoraria.ObtenerZonaHorariaAsync(cancellationToken: cancellationToken);
            var hoyLocal = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));
            var desde = fechaDesde ?? hoyLocal;
            var hasta = fechaHasta ?? hoyLocal;
            var desdeUtc = TimeZoneInfo.ConvertTimeToUtc(desde.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), tz);
            var hastaUtc = TimeZoneInfo.ConvertTimeToUtc(hasta.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Unspecified), tz);

            var pagosGestores = await _db.Pagos
                .Where(p => !p.Anulado && p.FechaPago >= desdeUtc && p.FechaPago <= hastaUtc && p.Prestamo.GestorId != null)
                .GroupBy(p => p.Prestamo!.GestorId!)
                .Select(g => new { GestorId = g.Key, Recaudado = g.Sum(p => p.MontoPagado), CantidadCobros = g.Count() })
                .ToListAsync(cancellationToken);

            var gestionesGestores = await _db.RegistrosGestion
                .Where(r => r.GestionCobranza != null && r.GestionCobranza.GestorId != null)
                .GroupBy(r => r.GestionCobranza!.GestorId!)
                .Select(g => new { GestorId = g.Key, Cantidad = g.Count() })
                .ToListAsync(cancellationToken);

            var carteraGestores = await _db.Prestamos
                .Where(p => p.GestorId != null)
                .GroupBy(p => p.GestorId!)
                .Select(g => new
                {
                    GestorId = g.Key,
                    CarteraAsignada = g.Sum(p => p.SaldoPendiente),
                    CarteraEnMora = g.Where(p => p.Estado.Nombre == "Mora").Sum(p => p.SaldoPendiente)
                })
                .ToListAsync(cancellationToken);

            var nombresGestores = await _db.GestoresCobranza
                .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, cancellationToken);

            var todosIds = pagosGestores.Select(p => p.GestorId)
                .Union(gestionesGestores.Select(g => g.GestorId))
                .Union(carteraGestores.Select(c => c.GestorId))
                .Distinct()
                .ToList();

            return todosIds.Select(id =>
            {
                var pago = pagosGestores.FirstOrDefault(p => p.GestorId == id);
                var gestion = gestionesGestores.FirstOrDefault(g => g.GestorId == id);
                var cartera = carteraGestores.FirstOrDefault(c => c.GestorId == id);

                var carteraAsignada = cartera?.CarteraAsignada ?? 0m;
                var carteraEnMora = cartera?.CarteraEnMora ?? 0m;
                var pctMora = carteraAsignada > 0 ? Math.Round(carteraEnMora / carteraAsignada * 100, 2) : 0m;

                return new RankingGestorDto
                {
                    GestorId = id,
                    GestorNombre = nombresGestores.GetValueOrDefault(id, id),
                    Recaudado = pago?.Recaudado ?? 0m,
                    CantidadCobros = pago?.CantidadCobros ?? 0,
                    CantidadGestiones = gestion?.Cantidad ?? 0,
                    CarteraAsignada = carteraAsignada,
                    CarteraEnMora = carteraEnMora,
                    PorcentajeMora = pctMora
                };
            })
            .OrderByDescending(x => x.Recaudado)
            .ToList();
        }

        public async Task<List<CarteraPorGestorDto>> GetCarteraPorGestorAsync(CancellationToken cancellationToken = default)
        {
            var pagadoId = (await _db.EstadosCuota.FirstOrDefaultAsync(e => e.Nombre == "Pagada", cancellationToken))?.Id;

            var prestamosPorGestor = await _db.Prestamos
                .Where(p => p.GestorId != null)
                .GroupBy(p => p.GestorId!)
                .Select(g => new
                {
                    GestorId = g.Key,
                    CantidadClientes = g.Select(p => p.ClienteId).Distinct().Count(),
                    CantidadPrestamos = g.Count(),
                    Capital = g.Sum(p => p.MontoAprobado),
                    SaldoPendiente = g.Sum(p => p.SaldoPendiente)
                })
                .ToListAsync(cancellationToken);

            var cuotasVencidas = await _db.PlanesPago
                .Include(p => p.Prestamo)
                .Where(p => p.EstadoCuotaId != pagadoId && p.Prestamo.GestorId != null)
                .GroupBy(p => p.Prestamo!.GestorId!)
                .Select(g => new { GestorId = g.Key, Cantidad = g.Count(), Monto = g.Sum(p => p.MontoCuota) })
                .ToListAsync(cancellationToken);

            var nombresGestores = await _db.GestoresCobranza
                .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, cancellationToken);

            return prestamosPorGestor.Select(g =>
            {
                var cuotas = cuotasVencidas.FirstOrDefault(c => c.GestorId == g.GestorId);
                return new CarteraPorGestorDto
                {
                    GestorId = g.GestorId,
                    GestorNombre = nombresGestores.GetValueOrDefault(g.GestorId, g.GestorId),
                    CantidadClientes = g.CantidadClientes,
                    CantidadPrestamos = g.CantidadPrestamos,
                    Capital = g.Capital,
                    SaldoPendiente = g.SaldoPendiente,
                    CantidadCuotasVencidas = cuotas?.Cantidad ?? 0,
                    MontoVencido = cuotas?.Monto ?? 0m
                };
            })
            .OrderByDescending(x => x.SaldoPendiente)
            .ToList();
        }

        public async Task<List<CobranzaDiariaDto>> GetCobranzaDiariaAsync(
            DateOnly fecha, string? gestorId, CancellationToken cancellationToken = default)
        {
            var tz = await _zonaHoraria.ObtenerZonaHorariaAsync(cancellationToken: cancellationToken);
            // FechaVencimiento y FechaPago se guardan como UTC (timestamp with time zone) en PostgreSQL.
            // Para "el día X" se convierten los límites locales del día a UTC.
            var desdeUtc = TimeZoneInfo.ConvertTimeToUtc(fecha.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), tz);
            var hastaUtc = TimeZoneInfo.ConvertTimeToUtc(fecha.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Unspecified), tz);

            var pagadoId = (await _db.EstadosCuota.FirstOrDefaultAsync(e => e.Nombre == "Pagada", cancellationToken))?.Id;

            var hoyLocal = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));
            var esFechaPasada = fecha < hoyLocal;
            var esFuturo = fecha > hoyLocal;
            var estadosPrestamoTerminales = new[] { "Pagado", "Cancelado", "Castigado", "Refinanciado" };

            // Base del reporte:
            //  - Fecha hoy/pasada: TODAS las cuotas que se debían pagar en D (vencimiento en D,
            //    pagadas o no) MÁS toda la mora al cierre de D (vencimiento < D y sin pagar ese día).
            //  - Fecha futura: solo las cuotas que vencen ese día y aún no están pagadas.
            var cuotasBase = esFuturo
                ? _db.PlanesPago.Where(c =>
                    c.FechaVencimiento >= desdeUtc
                    && c.FechaVencimiento <= hastaUtc
                    && c.EstadoCuotaId != pagadoId)
                : _db.PlanesPago.Where(c =>
                    c.FechaVencimiento <= hastaUtc
                    && c.Prestamo.Estado != null
                    && !estadosPrestamoTerminales.Contains(c.Prestamo.Estado.Nombre)
                    && (c.FechaVencimiento >= desdeUtc
                        || !(c.EstadoCuotaId == pagadoId
                             && (_db.Pagos.Any(p => !p.Anulado && p.PlanPagoId == c.Id && p.FechaPago <= hastaUtc)
                              || _db.PagosCuotas.Any(pc => pc.PlanPagoId == c.Id && pc.Pago != null && !pc.Pago.Anulado && pc.Pago.FechaPago <= hastaUtc)))));

            var cuotasQuery = cuotasBase.Select(c => new
            {
                c.Id,
                c.FechaVencimiento,
                c.NumeroCuota,
                c.MontoCuota,
                c.PrestamoId,
                c.Prestamo.Codigo,
                c.Prestamo.MontoAprobado,
                c.Prestamo.SaldoPendiente,
                c.Prestamo.FechaDesembolso,
                c.Prestamo.GestorId,
                c.Prestamo.Cliente.NombreCompleto,
                c.Prestamo.Cliente.NumeroDocumento,
            });

            if (!string.IsNullOrWhiteSpace(gestorId))
                cuotasQuery = cuotasQuery.Where(x => x.GestorId == gestorId);

            var cuotas = await cuotasQuery.ToListAsync(cancellationToken);

            // Pagos (no anulados) registrados ese día, agrupados por préstamo.
            var pagosDelDia = await _db.Pagos
                .Where(p => !p.Anulado && p.FechaPago >= desdeUtc && p.FechaPago <= hastaUtc)
                .GroupBy(p => p.PrestamoId)
                .Select(g => new { PrestamoId = g.Key, Total = g.Sum(p => p.MontoPagado) })
                .ToDictionaryAsync(x => x.PrestamoId, x => x.Total, cancellationToken);

            var nombresGestores = await _db.GestoresCobranza
                .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, cancellationToken);

            // Visitas (agendas) programadas en la fecha del reporte: "fecha programada" = día de la visita.
            var programadasDelDia = await _db.AgendasGestion
                .Where(a => a.RutaVisita != null
                         && a.RutaVisita.Fecha == fecha
                         && (a.GestionCobranzaId != null || a.GestionClienteId != null)
                         && a.EstadoAgenda.Nombre != "Cancelada")
                .Select(a => new
                {
                    PrestamoCobranza = a.GestionCobranzaId != null ? a.GestionCobranza!.PrestamoId : (Guid?)null,
                    PrestamoCliente = a.GestionClienteId != null ? a.GestionCliente!.PrestamoId : (Guid?)null,
                    a.GestorId,
                    a.FechaProgramada,
                })
                .ToListAsync(cancellationToken);

            var programadasPorPrestamo = programadasDelDia
                .Select(x => new { PrestamoId = x.PrestamoCobranza ?? x.PrestamoCliente, x.GestorId, x.FechaProgramada })
                .Where(x => x.PrestamoId.HasValue)
                .GroupBy(x => (x.PrestamoId!.Value, x.GestorId))
                .ToDictionary(g => g.Key, g => g.Min(x => x.FechaProgramada));

            // Un registro por PRÉSTAMO (el cliente puede salir varias veces si tiene varios préstamos):
            //  - Bloque 1 "Toca pago": cuota(s) que vencen el día D.
            //  - Bloque 2 "Mora": cuotas vencidas a la fecha D que no se pagaron ese día.
            var filas = (from g in cuotas.GroupBy(c => c.PrestamoId)
                         let cuotasDia = g.Where(c => c.FechaVencimiento >= desdeUtc && c.FechaVencimiento <= hastaUtc).ToList()
                         let cuotasMora = g.Where(c => c.FechaVencimiento < desdeUtc).ToList()
                         let tocaPago = cuotasDia.Count > 0
                         let primera = g.First()
                         where tocaPago || cuotasMora.Count > 0
                         select new CobranzaDiariaDto
                         {
                             GestorId = primera.GestorId,
                             GestorNombre = primera.GestorId is not null
                                 ? nombresGestores.GetValueOrDefault(primera.GestorId, "Sin gestor")
                                 : "Sin gestor",
                             PrestamoId = g.Key,
                             PrestamoCodigo = primera.Codigo,
                             ClienteNombre = primera.NombreCompleto,
                             ClienteDocumento = primera.NumeroDocumento,
                             NumeroCuota = cuotasDia.Count == 1 ? cuotasDia[0].NumeroCuota : 0,
                             MontoCuota = cuotasDia.Sum(c => c.MontoCuota),
                             MontoPrestamo = primera.MontoAprobado,
                             SaldoPendiente = primera.SaldoPendiente,
                             FechaPrestamo = primera.FechaDesembolso,
                             FechaVencimiento = cuotasDia.FirstOrDefault()?.FechaVencimiento,
                             CuotasVencidas = cuotasMora.Count,
                             MontoVencido = cuotasMora.Sum(c => c.MontoCuota),
                             FechaProgramada = programadasPorPrestamo.TryGetValue((g.Key, primera.GestorId ?? string.Empty), out var fechaProgramada) ? fechaProgramada : null,
                             MontoPagadoDia = pagosDelDia.TryGetValue(g.Key, out var total) ? total : null,
                             TocaPagoHoy = tocaPago,
                             EstadoPago = pagosDelDia.ContainsKey(g.Key) ? "Pagó"
                                 : esFechaPasada ? "No pagó"
                                 : "Por cobrar",
                         }).ToList();

            // Préstamos que pagaron ese día sin cuota que venza en D ni mora (pago anticipado):
            // igual se listan en el bloque del día para que el gestor vea todos los pagos cobrados.
            if (!esFuturo)
            {
                var idsConFila = filas.Select(f => f.PrestamoId).ToHashSet();
                var idsExtra = pagosDelDia.Keys.Where(id => !idsConFila.Contains(id)).ToList();

                if (idsExtra.Count > 0)
                {
                    var extraQuery = _db.Prestamos
                        .Where(p => idsExtra.Contains(p.Id))
                        .Select(p => new
                        {
                            p.Id,
                            p.Codigo,
                            p.MontoAprobado,
                            p.SaldoPendiente,
                            p.FechaDesembolso,
                            p.GestorId,
                            p.Cliente.NombreCompleto,
                            p.Cliente.NumeroDocumento,
                        });

                    if (!string.IsNullOrWhiteSpace(gestorId))
                        extraQuery = extraQuery.Where(x => x.GestorId == gestorId);

                    foreach (var p in await extraQuery.ToListAsync(cancellationToken))
                    {
                        filas.Add(new CobranzaDiariaDto
                        {
                            GestorId = p.GestorId,
                            GestorNombre = p.GestorId is not null
                                ? nombresGestores.GetValueOrDefault(p.GestorId, "Sin gestor")
                                : "Sin gestor",
                            PrestamoId = p.Id,
                            PrestamoCodigo = p.Codigo,
                            ClienteNombre = p.NombreCompleto,
                            ClienteDocumento = p.NumeroDocumento,
                            NumeroCuota = 0,
                            MontoCuota = 0m,
                            MontoPrestamo = p.MontoAprobado,
                            SaldoPendiente = p.SaldoPendiente,
                            FechaPrestamo = p.FechaDesembolso,
                            CuotasVencidas = 0,
                            MontoVencido = 0m,
                            FechaProgramada = programadasPorPrestamo.TryGetValue((p.Id, p.GestorId ?? string.Empty), out var fechaProgramadaExtra) ? fechaProgramadaExtra : null,
                            MontoPagadoDia = pagosDelDia.GetValueOrDefault(p.Id),
                            TocaPagoHoy = true,
                            EstadoPago = "Pagó",
                        });
                    }
                }
            }

            return filas
                .OrderBy(x => x.GestorNombre)
                .ThenByDescending(x => x.TocaPagoHoy)
                .ThenBy(x => x.ClienteNombre)
                .ThenBy(x => x.PrestamoCodigo)
                .ToList();
        }

        private static List<int> ParseRangos(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return [7, 15, 30, 90];

            return valor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var n) ? n : 0)
                .Where(n => n > 0)
                .OrderBy(n => n)
                .ToList();
        }

        private static List<VencimientoRangoItemDto> BuildRangosDesdeCutoffs(List<int> cutoffs)
        {
            var rangos = new List<VencimientoRangoItemDto>
            {
                new() { Clave = "r0", Nombre = "Al día", DiasDesde = 0, DiasHasta = 0 }
            };

            for (int i = 0; i < cutoffs.Count; i++)
            {
                var desde = i == 0 ? 1 : cutoffs[i - 1] + 1;
                var hasta = cutoffs[i];
                var clave = $"r{i + 1}";
                var nombre = i == 0
                    ? $"1 - {hasta} días"
                    : $"{desde} - {hasta} días";
                rangos.Add(new VencimientoRangoItemDto { Clave = clave, Nombre = nombre, DiasDesde = desde, DiasHasta = hasta });
            }

            var ultimo = cutoffs.LastOrDefault();
            rangos.Add(new VencimientoRangoItemDto
            {
                Clave = $"r{cutoffs.Count + 1}",
                Nombre = $"Más de {ultimo} días",
                DiasDesde = ultimo + 1,
                DiasHasta = null
            });

            return rangos;
        }
    }
}
