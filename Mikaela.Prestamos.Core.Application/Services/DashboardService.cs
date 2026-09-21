using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly PrestamosDbContext _db;
        private readonly IZonaHorariaService _zonaHoraria;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;
        private readonly IMoraService _moraService;

        public DashboardService(PrestamosDbContext db, IZonaHorariaService zonaHoraria, ICurrentUserContext currentUser, IUserSupervisionAssignmentRepository supervisorRepo, IMoraService moraService)
        {
            _db = db;
            _zonaHoraria = zonaHoraria;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
            _moraService = moraService;
        }

        public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
        {
            var tz = await _zonaHoraria.ObtenerZonaHorariaAsync(cancellationToken: cancellationToken);
            var utcNow = DateTime.UtcNow;
            var nowLocal = TimeZoneInfo.ConvertTimeFromUtc(utcNow, tz);
            var todayLocal = nowLocal.Date;

            var startOfMonthLocal = new DateTime(todayLocal.Year, todayLocal.Month, 1);
            var startOfMonthUtc = TimeZoneInfo.ConvertTimeToUtc(startOfMonthLocal, tz);
            var startNextMonthUtc = TimeZoneInfo.ConvertTimeToUtc(startOfMonthLocal.AddMonths(1), tz);
            var sixMonthsAgoUtc = TimeZoneInfo.ConvertTimeToUtc(startOfMonthLocal.AddMonths(-5), tz);
            var hoyInicioUtc = TimeZoneInfo.ConvertTimeToUtc(todayLocal, tz);
            var mananaInicioUtc = TimeZoneInfo.ConvertTimeToUtc(todayLocal.AddDays(1), tz);

            var dto = new DashboardDto();

            var userId = _currentUser.UserId;
            var subordinateIds = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(userId, cancellationToken);
            var seeAllClientes = _currentUser.Permissions.Contains("Clientes.ReadAll");
            var seeAllPrestamos = _currentUser.Permissions.Contains("Prestamos.ReadAll");
            var seeAllSolicitudes = _currentUser.Permissions.Contains("Solicitudes.ReadAll");
            var seeAllPagos = _currentUser.Permissions.Contains("Pagos.ReadAll");
            var seeAllCobranza = _currentUser.Permissions.Contains("Cobranza.ReadAll");

            // La verificación de mora corre en MoraBackgroundService; no bloquear el dashboard.
            var gestorScopeIds = new List<string> { userId };
            gestorScopeIds.AddRange(subordinateIds);

            var estadosPrestamo = await _db.EstadosPrestamo.ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);
            var estadosSolicitud = await _db.EstadosSolicitud.ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);
            var estadosGestion = await _db.EstadosGestionCobranza.ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);

            var activoId = estadosPrestamo.GetValueOrDefault("Activo");
            var moraId = estadosPrestamo.GetValueOrDefault("Mora");
            var borradorId = estadosSolicitud.GetValueOrDefault("Borrador");
            var enRevisionId = estadosSolicitud.GetValueOrDefault("EnRevisión");
            var pendienteDesembolsoId = estadosGestion.GetValueOrDefault("PendienteDesembolso");

            var solicitudesPendientesIds = new[] { borradorId, enRevisionId }.Where(id => id != Guid.Empty).ToList();

            // Clientes: total + activos en una sola consulta.
            var clienteStats = await _db.Clientes
                .Where(c => seeAllClientes || c.GestorId == userId || (c.GestorId != null && subordinateIds.Contains(c.GestorId)))
                .GroupBy(c => c.IsActive)
                .Select(g => new { IsActive = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.IsActive, cancellationToken);
            dto.TotalClientes = clienteStats.Values.Sum(s => s.Count);
            dto.ClientesActivos = clienteStats.TryGetValue(true, out var activos) ? activos.Count : 0;

            // Distribución de préstamos por estado: cubre activos, mora y cartera en un solo viaje a BD.
            var distribucionRaw = await _db.Prestamos
                .Where(p => seeAllPrestamos || p.GestorId == userId || (p.GestorId != null && subordinateIds.Contains(p.GestorId)))
                .GroupBy(p => p.EstadoId)
                .Select(g => new { EstadoId = g.Key, Cantidad = g.Count(), MontoTotal = g.Sum(p => p.SaldoPendiente) })
                .ToListAsync(cancellationToken);

            var estadoIdToNombre = estadosPrestamo.ToDictionary(e => e.Value, e => e.Key);

            dto.DistribucionCartera = distribucionRaw
                .Select(r => new DistribucionEstadoDto
                {
                    Estado = estadoIdToNombre.GetValueOrDefault(r.EstadoId, "Desconocido"),
                    Cantidad = r.Cantidad,
                    MontoTotal = r.MontoTotal
                })
                .ToList();

            dto.PrestamosActivos = distribucionRaw
                .Where(r => r.EstadoId == activoId || r.EstadoId == moraId)
                .Sum(r => r.Cantidad);
            dto.PrestamosEnMora = distribucionRaw
                .Where(r => r.EstadoId == moraId)
                .Sum(r => r.Cantidad);
            dto.TotalCartera = distribucionRaw
                .Where(r => r.EstadoId == activoId || r.EstadoId == moraId)
                .Sum(r => r.MontoTotal);
            dto.CarteraEnMora = distribucionRaw
                .Where(r => r.EstadoId == moraId)
                .Sum(r => r.MontoTotal);

            // Préstamos finalizados con saldo: conteo + monto en una consulta.
            var finalizadosStats = await _db.Prestamos
                .Where(p => p.FechaVencimiento < hoyInicioUtc && p.SaldoPendiente > 0
                    && (seeAllPrestamos || p.GestorId == userId || (p.GestorId != null && subordinateIds.Contains(p.GestorId))))
                .GroupBy(p => p.TenantId)
                .Select(g => new { Count = g.Count(), Monto = g.Sum(p => p.SaldoPendiente) })
                .FirstOrDefaultAsync(cancellationToken);
            dto.PrestamosFinalizadosConSaldo = finalizadosStats?.Count ?? 0;
            dto.CarteraFinalizadosConSaldo = finalizadosStats?.Monto ?? 0;

            // Solicitudes pendientes.
            dto.SolicitudesPendientes = await _db.SolicitudesCredito
                .Where(s => solicitudesPendientesIds.Contains(s.EstadoId)
                    && (seeAllSolicitudes || s.GestorId == userId || (s.GestorId != null && subordinateIds.Contains(s.GestorId))))
                .CountAsync(cancellationToken);

            // Pagos del mes: suma + conteo en una consulta.
            var pagosStats = await _db.Pagos
                .Where(p => !p.Anulado && p.FechaPago >= startOfMonthUtc && p.FechaPago < startNextMonthUtc
                    && (seeAllPagos || p.Prestamo.GestorId == userId || (p.Prestamo.GestorId != null && subordinateIds.Contains(p.Prestamo.GestorId))))
                .GroupBy(p => p.TenantId)
                .Select(g => new { Count = g.Count(), Monto = g.Sum(p => p.MontoPagado) })
                .FirstOrDefaultAsync(cancellationToken);
            dto.PagosDelMesCount = pagosStats?.Count ?? 0;
            dto.PagosDelMes = pagosStats?.Monto ?? 0;

            // Desembolsos de los últimos 6 meses.
            var desembolsosRaw = await _db.Prestamos
                .Where(p => p.FechaDesembolso >= sixMonthsAgoUtc && p.EstadoId == activoId
                    && (seeAllPrestamos || p.GestorId == userId || (p.GestorId != null && subordinateIds.Contains(p.GestorId))))
                .Select(p => new { Fecha = p.FechaDesembolso, Monto = p.MontoAprobado })
                .ToListAsync(cancellationToken);

            dto.DesembolsosUltimosMeses = desembolsosRaw
                .GroupBy(p =>
                {
                    var local = TimeZoneInfo.ConvertTimeFromUtc(p.Fecha, tz);
                    return new { local.Year, local.Month };
                })
                .Select(g => new DesembolsoMensualDto
                {
                    Anio = g.Key.Year,
                    MesNumero = g.Key.Month,
                    Mes = GetMonthName(g.Key.Month),
                    Monto = g.Sum(p => p.Monto)
                })
                .OrderBy(d => d.Anio).ThenBy(d => d.MesNumero)
                .ToList();

            // Listados recientes.
            dto.UltimasSolicitudes = await _db.SolicitudesCredito
                .Where(s => solicitudesPendientesIds.Contains(s.EstadoId)
                    && (seeAllSolicitudes || s.GestorId == userId || (s.GestorId != null && subordinateIds.Contains(s.GestorId))))
                .OrderByDescending(s => s.CreatedAt)
                .Take(5)
                .Select(s => new SolicitudRecienteDto
                {
                    Id = s.Id,
                    Cliente = s.NombreSolicitante ?? "",
                    Monto = s.MontoSolicitado,
                    Estado = s.Estado.Nombre,
                    Fecha = s.CreatedAt
                })
                .ToListAsync(cancellationToken);

            dto.UltimosPagos = await _db.Pagos
                .Where(p => !p.Anulado
                    && (seeAllPagos || p.Prestamo.GestorId == userId || (p.Prestamo.GestorId != null && subordinateIds.Contains(p.Prestamo.GestorId))))
                .OrderByDescending(p => p.FechaPago)
                .Take(5)
                .Select(p => new PagoRecienteDto
                {
                    Id = p.Id,
                    Cliente = p.Prestamo.Cliente.NombreCompleto,
                    Monto = p.MontoPagado,
                    FechaPago = p.FechaPago
                })
                .ToListAsync(cancellationToken);

            dto.MoraAlertas = await _db.Prestamos
                .Where(p => p.EstadoId == moraId
                    && (seeAllPrestamos || p.GestorId == userId || (p.GestorId != null && subordinateIds.Contains(p.GestorId))))
                .OrderByDescending(p => p.SaldoPendiente)
                .Take(10)
                .Select(p => new MoraAlertDto
                {
                    PrestamoId = p.Id,
                    Cliente = p.Cliente.NombreCompleto,
                    SaldoPendiente = p.SaldoPendiente,
                    FechaVencimiento = p.FechaVencimiento
                })
                .ToListAsync(cancellationToken);

            foreach (var alerta in dto.MoraAlertas)
            {
                alerta.DiasVencido = (int)(utcNow - alerta.FechaVencimiento.ToUniversalTime()).TotalDays;
            }

            dto.CuotasProximasMora = await _moraService.ObtenerCuotasProximasMoraAsync(seeAllCobranza, gestorScopeIds, cancellationToken);

            // Métricas de gestión.
            dto.GestionesDelDia = await _db.RegistrosGestion
                .Where(r => r.FechaGestion >= hoyInicioUtc && r.FechaGestion < mananaInicioUtc
                    && (seeAllCobranza || r.GestionCobranza!.GestorId == userId || (r.GestionCobranza!.GestorId != null && subordinateIds.Contains(r.GestionCobranza!.GestorId))))
                .CountAsync(cancellationToken);

            dto.DesembolsosPendientes = await _db.GestionesCobranza
                .Where(g => g.EstadoId == pendienteDesembolsoId
                    && (seeAllCobranza || g.GestorId == userId || (g.GestorId != null && subordinateIds.Contains(g.GestorId))))
                .CountAsync(cancellationToken);

            dto.GestionesRecientes = await _db.RegistrosGestion
                .Where(r => seeAllCobranza || r.GestionCobranza!.GestorId == userId || (r.GestionCobranza!.GestorId != null && subordinateIds.Contains(r.GestionCobranza!.GestorId)))
                .OrderByDescending(r => r.FechaGestion)
                .Take(5)
                .Select(r => new GestionRecienteDto
                {
                    Id = r.Id,
                    PrestamoCodigo = r.GestionCobranza!.Prestamo!.Codigo,
                    Cliente = r.GestionCobranza!.Prestamo!.Cliente!.NombreCompleto,
                    TipoGestion = r.TipoGestion.Nombre,
                    Gestor = r.GestionCobranza.GestorNombre ?? "",
                    FechaGestion = r.FechaGestion,
                    Resultado = r.Resultado
                })
                .ToListAsync(cancellationToken);

            return dto;
        }

        private static string GetMonthName(int month) => month switch
        {
            1 => "Enero", 2 => "Febrero", 3 => "Marzo", 4 => "Abril",
            5 => "Mayo", 6 => "Junio", 7 => "Julio", 8 => "Agosto",
            9 => "Septiembre", 10 => "Octubre", 11 => "Noviembre", 12 => "Diciembre",
            _ => month.ToString()
        };
    }
}
