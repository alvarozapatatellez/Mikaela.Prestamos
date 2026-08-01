using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly PrestamosDbContext _db;
        private readonly IZonaHorariaService _zonaHoraria;

        public DashboardService(PrestamosDbContext db, IZonaHorariaService zonaHoraria)
        {
            _db = db;
            _zonaHoraria = zonaHoraria;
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

            dto.TotalClientes = await _db.Clientes.CountAsync(cancellationToken);
            dto.ClientesActivos = await _db.Clientes.CountAsync(c => c.IsActive, cancellationToken);

            var estadosPrestamo = await _db.EstadosPrestamo.ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);
            var estadosSolicitud = await _db.EstadosSolicitud.ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);
            var estadosGestion = await _db.EstadosGestionCobranza.ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);

            var activoId = estadosPrestamo.GetValueOrDefault("Activo");
            var moraId = estadosPrestamo.GetValueOrDefault("Mora");
            var enRevisionId = estadosSolicitud.GetValueOrDefault("EnRevisión");
            var pendienteDesembolsoId = estadosGestion.GetValueOrDefault("PendienteDesembolso");

            dto.PrestamosActivos = await _db.Prestamos.CountAsync(p => p.EstadoId == activoId, cancellationToken);
            dto.PrestamosEnMora = await _db.Prestamos.CountAsync(p => p.EstadoId == moraId, cancellationToken);
            dto.SolicitudesPendientes = await _db.SolicitudesCredito.CountAsync(s => s.EstadoId == enRevisionId, cancellationToken);

            dto.TotalCartera = await _db.Prestamos
                .Where(p => p.EstadoId == activoId || p.EstadoId == moraId)
                .SumAsync(p => p.SaldoPendiente, cancellationToken);

            dto.CarteraEnMora = await _db.Prestamos
                .Where(p => p.EstadoId == moraId)
                .SumAsync(p => p.SaldoPendiente, cancellationToken);

            dto.PagosDelMes = await _db.Pagos
                .Where(p => !p.Anulado && p.FechaPago >= startOfMonthUtc && p.FechaPago < startNextMonthUtc)
                .SumAsync(p => p.MontoPagado, cancellationToken);

            dto.PagosDelMesCount = await _db.Pagos
                .Where(p => !p.Anulado && p.FechaPago >= startOfMonthUtc && p.FechaPago < startNextMonthUtc)
                .CountAsync(cancellationToken);

            var desembolsosRaw = await _db.Prestamos
                .Where(p => p.FechaDesembolso >= sixMonthsAgoUtc && p.EstadoId == activoId)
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

            var distribucionRaw = await _db.Prestamos
                .GroupBy(p => p.EstadoId)
                .Select(g => new { EstadoId = g.Key, Cantidad = g.Count(), MontoTotal = g.Sum(p => p.SaldoPendiente) })
                .ToListAsync(cancellationToken);

            var estadoNombres = await _db.EstadosPrestamo.ToDictionaryAsync(e => e.Id, e => e.Nombre, cancellationToken);

            dto.DistribucionCartera = distribucionRaw
                .Select(r => new DistribucionEstadoDto
                {
                    Estado = estadoNombres.GetValueOrDefault(r.EstadoId, "Desconocido"),
                    Cantidad = r.Cantidad,
                    MontoTotal = r.MontoTotal
                })
                .ToList();

            dto.UltimasSolicitudes = await _db.SolicitudesCredito
                .Where(s => s.EstadoId == enRevisionId)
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
                .Where(p => !p.Anulado)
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
                .Where(p => p.EstadoId == moraId)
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

            dto.GestionesDelDia = await _db.RegistrosGestion
                .CountAsync(r => r.FechaGestion >= hoyInicioUtc && r.FechaGestion < mananaInicioUtc, cancellationToken);

            dto.DesembolsosPendientes = await _db.GestionesCobranza
                .CountAsync(g => g.EstadoId == pendienteDesembolsoId, cancellationToken);

            dto.GestionesRecientes = await _db.RegistrosGestion
                .OrderByDescending(r => r.FechaGestion)
                .Take(5)
                .Select(r => new GestionRecienteDto
                {
                    Id = r.Id,
                    PrestamoCodigo = r.GestionCobranza.Prestamo.Codigo,
                    Cliente = r.GestionCobranza.Prestamo.Cliente.NombreCompleto,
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
