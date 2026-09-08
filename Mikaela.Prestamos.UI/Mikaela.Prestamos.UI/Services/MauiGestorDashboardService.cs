using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Construye el resumen del día del gestor a partir de la BD local (offline-first).
    /// </summary>
    public class MauiGestorDashboardService : IGestorDashboardService
    {
        private readonly IAuthService _auth;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IOfflineSyncService _sync;

        public MauiGestorDashboardService(
            IAuthService auth,
            IDbContextFactory<LocalDbContext> dbFactory,
            IOfflineSyncService sync)
        {
            _auth = auth;
            _dbFactory = dbFactory;
            _sync = sync;
        }

        public async Task<GestorDashboardDto> GetDashboardAsync(CancellationToken ct = default)
        {
            var dto = new GestorDashboardDto { EsGestor = true, IsOnline = _sync.IsOnline };

            var user = await _auth.GetCurrentUserAsync();
            if (user is null)
                return dto;

            dto.NombreGestor = user.FullName ?? user.Email;

            try
            {
                await using var db = await _dbFactory.CreateDbContextAsync(ct);

                var gestor = await db.Gestores
                    .AsNoTracking()
                    .FirstOrDefaultAsync(g => g.AuthUserId == user.UserId.ToString(), ct);
                if (gestor is not null)
                    dto.NombreGestor = gestor.NombreCompleto;

                var hoy = DateOnly.FromDateTime(DateTime.Today);
                var gestorId = user.UserId.ToString();
                var inicioHoyUtc = DateTime.Today.ToUniversalTime();

                var rutasHoy = await db.Rutas
                    .AsNoTracking()
                    .Include(r => r.Visitas)
                    .ThenInclude(v => v.Pago)
                    .Where(r => r.GestorId == gestorId && r.Fecha == hoy)
                    .ToListAsync(ct);

                var visitas = rutasHoy.SelectMany(r => r.Visitas).ToList();

                dto.TotalVisitasHoy = visitas.Count;
                dto.VisitasPendientes = visitas.Count(v => v.EstadoAgendaNombre == "Pendiente");
                dto.VisitasEnCurso = visitas.Count(v => v.EstadoAgendaNombre == "EnCurso");
                dto.VisitasRealizadas = visitas.Count(v => v.EstadoAgendaNombre == "Realizada");
                dto.VisitasCanceladas = visitas.Count(v => v.EstadoAgendaNombre == "Cancelada");
                dto.RecaudadoHoy = await db.Pagos
                    .AsNoTracking()
                    .Where(p => p.FechaPago >= hoy.ToDateTime(TimeOnly.MinValue)
                             && p.FechaPago < hoy.ToDateTime(TimeOnly.MinValue).AddDays(1))
                    .SumAsync(p => p.MontoPagado, ct);

                dto.ClientesNuevos = await db.ClientesProspecto
                    .AsNoTracking()
                    .CountAsync(p => p.UpdatedAt >= inicioHoyUtc, ct);

                var activa = rutasHoy.FirstOrDefault(r => r.EstadoRutaNombre is "Programada" or "EnCurso");
                if (activa is not null)
                {
                    dto.TieneRutaActiva = true;
                    dto.RutaActivaId = activa.ServerRutaId ?? activa.Id;
                    dto.RutaActivaNombre = activa.Nombre;
                }
            }
            catch
            {
                // Sin BD local todavía: devolver el resumen vacío.
            }

            dto.PendientesSync = _sync.PendingCount;
            return dto;
        }
    }
}
