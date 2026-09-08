using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Cierre diario offline-first del gestor: guarda el cuadre (montos y conteos del día)
    /// localmente en SQLite y lo sincroniza como CierreDiario al servidor cuando hay conexión.
    /// </summary>
    public class MauiCierreDiarioService : ICierreDiarioService
    {
        private readonly IConnectivityMonitor _connectivity;
        private readonly IApiService _api;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IAuthService _auth;

        public MauiCierreDiarioService(
            IConnectivityMonitor connectivity,
            IApiService api,
            IDbContextFactory<LocalDbContext> dbFactory,
            IAuthService auth)
        {
            _connectivity = connectivity;
            _api = api;
            _dbFactory = dbFactory;
            _auth = auth;
        }

        public async Task<CierreDiarioDto?> UpsertAsync(UpsertCierreDiarioRequest request)
        {
            var user = await _auth.GetCurrentUserAsync();
            var gestorId = !string.IsNullOrWhiteSpace(request.GestorId)
                ? request.GestorId.Trim()
                : user?.UserId.ToString() ?? string.Empty;

            var fecha = request.FechaCierre.Date;
            var conteos = await ObtenerConteosDelDiaAsync(fecha);

            var paraEnviar = new UpsertCierreDiarioRequest
            {
                GestorId = gestorId,
                FechaCierre = fecha,
                MontoRecaudado = request.MontoRecaudado,
                MontoPrestado = request.MontoPrestado,
                Diferencia = request.Diferencia,
                CantidadCobros = conteos.CantidadCobros,
                CantidadGestiones = conteos.CantidadGestiones,
                CantidadSolicitudes = conteos.CantidadSolicitudes,
                CantidadCaptaciones = conteos.CantidadCaptaciones,
                CantidadDesembolsos = conteos.CantidadDesembolsos,
                Observaciones = request.Observaciones,
                Estado = string.IsNullOrWhiteSpace(request.Estado) ? "Cerrado" : request.Estado,
            };

            if (_connectivity.IsOnline)
            {
                try
                {
                    var creado = await _api.PostAsync<CierreDiarioDto>("cierresdiarios", paraEnviar);
                    if (creado is not null)
                    {
                        await GuardarLocalAsync(paraEnviar, creado.Id, synced: true);
                        return creado;
                    }
                }
                catch
                {
                    // Si el servidor no responde, se guarda localmente y se encola.
                }
            }

            return await GuardarLocalAsync(paraEnviar, serverCierreId: null, synced: false);
        }

        public async Task<List<CierreDiarioDto>> GetByGestorAsync(string gestorId, DateTime? desde = null, DateTime? hasta = null)
        {
            if (_connectivity.IsOnline)
            {
                try
                {
                    var query = $"cierresdiarios/gestor/{Uri.EscapeDataString(gestorId)}";
                    var partes = new List<string>();
                    if (desde.HasValue) partes.Add($"desde={Uri.EscapeDataString(desde.Value.ToString("O"))}");
                    if (hasta.HasValue) partes.Add($"hasta={Uri.EscapeDataString(hasta.Value.ToString("O"))}");
                    if (partes.Count > 0) query += "?" + string.Join("&", partes);
                    return await _api.GetListAsync<CierreDiarioDto>(query);
                }
                catch
                {
                    // Caer a datos locales.
                }
            }

            await using var db = await _dbFactory.CreateDbContextAsync();
            var inicio = desde ?? DateTime.Today;
            var fin = hasta ?? inicio;

            var items = await db.CierresDiarios
                .AsNoTracking()
                .Where(c => c.GestorId == gestorId && c.FechaCierre >= inicio.Date && c.FechaCierre <= fin.Date)
                .OrderByDescending(c => c.FechaCierre)
                .ToListAsync();

            return items.Select(MapLocalToDto).ToList();
        }

        public async Task<List<CierreDiarioDto>> GetByRangoAsync(DateTime desde, DateTime hasta)
        {
            if (_connectivity.IsOnline)
            {
                try
                {
                    var query = $"cierresdiarios/rango?desde={Uri.EscapeDataString(desde.ToString("O"))}&hasta={Uri.EscapeDataString(hasta.ToString("O"))}";
                    return await _api.GetListAsync<CierreDiarioDto>(query);
                }
                catch
                {
                    // Caer a datos locales.
                }
            }

            await using var db = await _dbFactory.CreateDbContextAsync();
            var items = await db.CierresDiarios
                .AsNoTracking()
                .Where(c => c.FechaCierre >= desde.Date && c.FechaCierre <= hasta.Date)
                .OrderBy(c => c.FechaCierre)
                .ToListAsync();

            return items.Select(MapLocalToDto).ToList();
        }

        public async Task<List<ResumenCierreMensualDto>> ResumenMensualAsync(int anio, int mes, string? gestorId = null)
        {
            if (_connectivity.IsOnline)
            {
                try
                {
                    var query = $"cierresdiarios/resumen-mensual?anio={anio}&mes={mes}";
                    if (!string.IsNullOrWhiteSpace(gestorId))
                        query += $"&gestorId={Uri.EscapeDataString(gestorId)}";
                    return await _api.GetListAsync<ResumenCierreMensualDto>(query);
                }
                catch
                {
                    // Calcular localmente.
                }
            }

            var desde = new DateTime(anio, mes, 1);
            var hasta = desde.AddMonths(1).AddDays(-1);

            await using var db = await _dbFactory.CreateDbContextAsync();
            var items = await db.CierresDiarios
                .AsNoTracking()
                .Where(c => c.FechaCierre >= desde && c.FechaCierre <= hasta)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(gestorId))
                items = items.Where(c => c.GestorId == gestorId.Trim()).ToList();

            return items
                .GroupBy(c => c.GestorId)
                .Select(g => new ResumenCierreMensualDto
                {
                    GestorId = g.Key,
                    GestorNombre = g.Key,
                    Anio = anio,
                    Mes = mes,
                    DiasConCierre = g.Count(),
                    MontoRecaudado = g.Sum(c => c.MontoRecaudado),
                    MontoPrestado = g.Sum(c => c.MontoPrestado),
                    Diferencia = g.Sum(c => c.Diferencia),
                    CantidadCobros = g.Sum(c => c.CantidadCobros),
                    CantidadGestiones = g.Sum(c => c.CantidadGestiones),
                    CantidadSolicitudes = g.Sum(c => c.CantidadSolicitudes),
                    CantidadCaptaciones = g.Sum(c => c.CantidadCaptaciones),
                    CantidadDesembolsos = g.Sum(c => c.CantidadDesembolsos),
                })
                .OrderByDescending(r => r.MontoRecaudado)
                .ToList();
        }

        private async Task<CierreDiarioDto?> GuardarLocalAsync(UpsertCierreDiarioRequest req, Guid? serverCierreId, bool synced)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();

            var cierre = await db.CierresDiarios
                .FirstOrDefaultAsync(c => c.GestorId == req.GestorId && c.FechaCierre == req.FechaCierre);

            if (cierre is null)
            {
                cierre = new CierreDiarioLocal
                {
                    Id = Guid.NewGuid(),
                    GestorId = req.GestorId ?? string.Empty,
                    FechaCierre = req.FechaCierre,
                };
                db.CierresDiarios.Add(cierre);
            }

            cierre.ServerCierreId = serverCierreId ?? cierre.ServerCierreId;
            cierre.MontoRecaudado = req.MontoRecaudado;
            cierre.MontoPrestado = req.MontoPrestado;
            cierre.Diferencia = req.Diferencia;
            cierre.CantidadCobros = req.CantidadCobros;
            cierre.CantidadGestiones = req.CantidadGestiones;
            cierre.CantidadSolicitudes = req.CantidadSolicitudes;
            cierre.CantidadCaptaciones = req.CantidadCaptaciones;
            cierre.CantidadDesembolsos = req.CantidadDesembolsos;
            cierre.Observaciones = req.Observaciones;
            cierre.Estado = req.Estado;
            cierre.IsSynced = synced;
            if (synced)
                cierre.ErrorSync = null;
            cierre.UpdatedAt = DateTime.UtcNow;

            if (!synced)
            {
                var yaEncolado = await db.SyncQueue
                    .AnyAsync(q => q.EntityType == "CierreDiario" && q.EntityId == cierre.Id);

                if (!yaEncolado)
                {
                    db.SyncQueue.Add(new SyncQueueItem
                    {
                        Id = Guid.NewGuid(),
                        EntityType = "CierreDiario",
                        EntityId = cierre.Id,
                        Operation = "Upsert",
                        PayloadJson = string.Empty,
                        Priority = 2,
                    });
                }
            }

            await db.SaveChangesAsync();
            return MapLocalToDto(cierre);
        }

        private async Task<ConteosDia> ObtenerConteosDelDiaAsync(DateTime fecha)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();

            var inicio = fecha.Date;
            var fin = inicio.AddDays(1);
            var inicioUtc = inicio.ToUniversalTime();
            var finUtc = inicioUtc.AddDays(1);

            var cobros = await db.Pagos.CountAsync(p => p.FechaPago >= inicio && p.FechaPago < fin);
            var gestiones = await db.ActividadesGestor.CountAsync(a => a.FechaGestion >= inicio && a.FechaGestion < fin);
            var solicitudes = await db.SolicitudesCreditoLocal.CountAsync(s => s.UpdatedAt >= inicioUtc && s.UpdatedAt < finUtc);
            var captaciones = await db.ClientesProspecto.CountAsync(c => c.UpdatedAt >= inicioUtc && c.UpdatedAt < finUtc);
            var desembolsos = await db.ActividadesGestor.CountAsync(a =>
                a.TipoGestionNombre == "Desembolso" && a.FechaGestion >= inicio && a.FechaGestion < fin);

            return new ConteosDia
            {
                CantidadCobros = cobros,
                CantidadGestiones = gestiones,
                CantidadSolicitudes = solicitudes,
                CantidadCaptaciones = captaciones,
                CantidadDesembolsos = desembolsos,
            };
        }

        private static CierreDiarioDto MapLocalToDto(CierreDiarioLocal c)
        {
            return new CierreDiarioDto
            {
                Id = c.ServerCierreId ?? c.Id,
                GestorId = c.GestorId,
                GestorNombre = c.GestorId,
                FechaCierre = c.FechaCierre,
                MontoRecaudado = c.MontoRecaudado,
                MontoPrestado = c.MontoPrestado,
                Diferencia = c.Diferencia,
                CantidadCobros = c.CantidadCobros,
                CantidadGestiones = c.CantidadGestiones,
                CantidadSolicitudes = c.CantidadSolicitudes,
                CantidadCaptaciones = c.CantidadCaptaciones,
                CantidadDesembolsos = c.CantidadDesembolsos,
                Observaciones = c.Observaciones,
                Estado = c.Estado,
                CreatedAt = c.UpdatedAt,
                UpdatedAt = c.UpdatedAt,
            };
        }

        private class ConteosDia
        {
            public int CantidadCobros { get; set; }
            public int CantidadGestiones { get; set; }
            public int CantidadSolicitudes { get; set; }
            public int CantidadCaptaciones { get; set; }
            public int CantidadDesembolsos { get; set; }
        }
    }
}
