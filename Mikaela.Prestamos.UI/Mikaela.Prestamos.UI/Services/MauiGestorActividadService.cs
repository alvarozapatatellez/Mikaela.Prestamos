using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;
using System.Text.Json;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Trazabilidad offline del gestor: persiste cada actividad en SQLite y la encola
    /// como RegistroGestion para sincronizar (OperacionSyncService hace el push).
    /// </summary>
    public class MauiGestorActividadService : IGestorActividadService
    {
        private const string CatalogoTiposGestionKey = "CATALOGO_tipos-gestion";

        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IAuthService _auth;

        public MauiGestorActividadService(IDbContextFactory<LocalDbContext> dbFactory, IAuthService auth)
        {
            _dbFactory = dbFactory;
            _auth = auth;
        }

        public async Task<Guid> RegistrarAsync(RegistrarActividadGestorRequest request)
        {
            var user = await _auth.GetCurrentUserAsync();
            var gestorId = user?.UserId.ToString() ?? string.Empty;

            var tipoGestionId = await ResolverTipoGestionIdAsync(request.TipoGestionNombre);

            var actividad = new ActividadGestorLocal
            {
                Id = Guid.NewGuid(),
                GestorId = gestorId,
                TipoGestionId = tipoGestionId ?? Guid.Empty,
                TipoGestionNombre = request.TipoGestionNombre ?? string.Empty,
                GestionCobranzaId = request.GestionCobranzaId,
                GestionClienteId = request.GestionClienteId,
                AgendaGestionId = request.AgendaGestionId,
                PrestamoId = request.PrestamoId,
                ClienteProspectoId = request.ClienteProspectoId,
                PagoLocalId = request.PagoLocalId,
                FechaGestion = request.FechaGestion,
                FechaInicio = request.FechaInicio,
                Resultado = request.Resultado,
                Notas = request.Notas,
                PersonaContacto = request.PersonaContacto,
                FirmaBase64 = request.FirmaBase64,
                EvidenciaFotografica = request.EvidenciaFotografica,
                Latitud = request.Latitud,
                Longitud = request.Longitud,
                Monto = request.Monto,
                UpdatedAt = DateTime.UtcNow,
            };

            await using var db = await _dbFactory.CreateDbContextAsync();

            db.ActividadesGestor.Add(actividad);
            db.SyncQueue.Add(new SyncQueueItem
            {
                Id = Guid.NewGuid(),
                EntityType = "RegistroGestion",
                EntityId = actividad.Id,
                Operation = "Create",
                PayloadJson = string.Empty,
                Priority = 3,
            });

            await db.SaveChangesAsync();
            return actividad.Id;
        }

        public async Task<List<ActividadGestorDto>> GetDelDiaAsync()
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var inicio = DateTime.Today;

            var items = await db.ActividadesGestor
                .AsNoTracking()
                .Where(a => a.FechaGestion >= inicio)
                .OrderByDescending(a => a.FechaGestion)
                .ToListAsync();

            return items.Select(a => new ActividadGestorDto
            {
                Id = a.Id,
                GestorId = a.GestorId,
                TipoGestionNombre = a.TipoGestionNombre,
                GestionCobranzaId = a.GestionCobranzaId,
                GestionClienteId = a.GestionClienteId,
                AgendaGestionId = a.AgendaGestionId,
                PrestamoId = a.PrestamoId,
                ClienteProspectoId = a.ClienteProspectoId,
                PagoLocalId = a.PagoLocalId,
                FechaGestion = a.FechaGestion,
                FechaInicio = a.FechaInicio,
                Resultado = a.Resultado,
                Notas = a.Notas,
                PersonaContacto = a.PersonaContacto,
                Latitud = a.Latitud,
                Longitud = a.Longitud,
                Monto = a.Monto,
                IsSynced = a.IsSynced,
                ErrorSync = a.ErrorSync,
            }).ToList();
        }

        public async Task<ResumenJornadaDto> GetResumenDelDiaAsync()
        {
            await using var db = await _dbFactory.CreateDbContextAsync();

            var inicio = DateTime.Today;
            var fin = inicio.AddDays(1);
            var inicioUtc = inicio.ToUniversalTime();
            var finUtc = inicioUtc.AddDays(1);

            var cobros = await db.Pagos.CountAsync(p => p.FechaPago >= inicio && p.FechaPago < fin);
            var gestiones = await db.ActividadesGestor.CountAsync(a => a.FechaGestion >= inicio && a.FechaGestion < fin);
            var captaciones = await db.ClientesProspecto.CountAsync(c => c.UpdatedAt >= inicioUtc && c.UpdatedAt < finUtc);
            var desembolsos = await db.ActividadesGestor.CountAsync(a =>
                a.TipoGestionNombre == "Desembolso" && a.FechaGestion >= inicio && a.FechaGestion < fin);

            return new ResumenJornadaDto
            {
                Cobros = cobros,
                Gestiones = gestiones,
                Captaciones = captaciones,
                Desembolsos = desembolsos,
            };
        }

        /// <summary>Resuelve el TipoGestionId desde el catálogo local cacheado; null si no está disponible.</summary>
        private async Task<Guid?> ResolverTipoGestionIdAsync(string? nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                return null;

            try
            {
                await using var db = await _dbFactory.CreateDbContextAsync();
                var config = await db.Configs.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Key == CatalogoTiposGestionKey);

                if (config?.Value is null)
                    return null;

                var catalog = JsonSerializer.Deserialize<List<CatalogoItemDto>>(config.Value) ?? new();
                return catalog.FirstOrDefault(t =>
                    t.Nombre?.Equals(nombre, StringComparison.OrdinalIgnoreCase) == true)?.Id;
            }
            catch
            {
                return null;
            }
        }
    }
}
