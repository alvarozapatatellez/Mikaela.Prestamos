using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;
using System.Text.Json;

namespace Mikaela.Prestamos.UI.Services
{
    public class OperacionSyncService : IOperacionSyncService
    {
        private readonly IRutaVisitaService _rutaApi;
        private readonly ILocalRutaVisitaService _localRuta;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IConnectivityMonitor _connectivity;
        private readonly ILogger<OperacionSyncService> _logger;

        public OperacionSyncService(
            IRutaVisitaService rutaApi,
            ILocalRutaVisitaService localRuta,
            IDbContextFactory<LocalDbContext> dbFactory,
            IConnectivityMonitor connectivity,
            ILogger<OperacionSyncService> logger)
        {
            _rutaApi = rutaApi;
            _localRuta = localRuta;
            _dbFactory = dbFactory;
            _connectivity = connectivity;
            _logger = logger;
        }

        public async Task<OperacionSyncResult> DescargarRutasDelDiaAsync(string gestorId, CancellationToken ct = default)
        {
            var result = new OperacionSyncResult();
            if (!_connectivity.IsOnline)
            {
                result.ErrorMessage = "Sin conexión a internet";
                return result;
            }

            try
            {
                var rutas = await _rutaApi.GetByGestorAsync(gestorId);
                foreach (var ruta in rutas)
                {
                    await GuardarRutaDesdeServidorAsync(ruta, ct);
                    result.Descargadas++;
                }

                result.Success = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error descargando rutas del día");
                result.Success = false;
                result.ErrorMessage = ex.Message;
            }

            return result;
        }

        public async Task<OperacionSyncResult> SincronizarCambiosPendientesAsync(CancellationToken ct = default)
        {
            var result = new OperacionSyncResult();
            if (!_connectivity.IsOnline)
            {
                result.ErrorMessage = "Sin conexión a internet";
                return result;
            }

            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var cola = await db.SyncQueue
                .OrderByDescending(q => q.Priority)
                .ThenBy(q => q.CreatedAt)
                .ToListAsync(ct);

            foreach (var item in cola)
            {
                try
                {
                    switch (item.EntityType)
                    {
                        case "Ruta":
                            await SubirRutaAsync(db, item, ct);
                            break;
                        case "Visita":
                            await SubirVisitaAsync(db, item, ct);
                            break;
                        case "Pago":
                            await SubirPagoAsync(db, item, ct);
                            break;
                        case "ClienteProspecto":
                            // TODO Fase 9.4
                            break;
                    }

                    db.SyncQueue.Remove(item);
                    result.Subidas++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sincronizando {EntityType} {EntityId}", item.EntityType, item.EntityId);
                    item.RetryCount++;
                    item.ErrorMessage = ex.Message;
                    item.LastAttemptAt = DateTime.UtcNow;
                    result.Errores++;
                }
            }

            await db.SaveChangesAsync(ct);
            result.Success = result.Errores == 0;
            return result;
        }

        private async Task GuardarRutaDesdeServidorAsync(RutaVisitaDto dto, CancellationToken ct)
        {
            var existing = await _localRuta.GetRutaByServerIdAsync(dto.Id, ct);
            var rutaId = existing?.Id ?? Guid.NewGuid();

            var ruta = new RutaLocal
            {
                Id = rutaId,
                ServerRutaId = dto.Id,
                Nombre = dto.Nombre ?? $"Ruta {dto.Fecha:yyyy-MM-dd}",
                Fecha = dto.Fecha,
                GestorId = dto.GestorId,
                GestorNombre = dto.GestorNombre,
                EstadoRutaNombre = dto.EstadoRutaNombre,
                EsRutaCobroAutomatica = dto.EsRutaCobroAutomatica,
                IsSynced = true,
                UpdatedAt = DateTime.UtcNow
            };

            var orden = 0;
            foreach (var v in dto.Visitas)
            {
                ruta.Visitas.Add(new VisitaLocal
                {
                    Id = Guid.NewGuid(),
                    ServerVisitaId = v.Id,
                    RutaLocalId = rutaId,
                    GestionCobranzaId = v.GestionCobranzaId,
                    GestionClienteId = v.GestionClienteId,
                    PrestamoId = v.PrestamoId,
                    ClienteNombre = v.ClienteNombre,
                    DireccionCliente = v.DireccionCliente,
                    TelefonoCliente = v.TelefonoCliente,
                    Orden = orden++,
                    FechaProgramada = v.FechaProgramada,
                    FechaInicio = v.FechaInicio,
                    FechaFin = v.FechaFin,
                    FechaRealizada = v.FechaRealizada,
                    EstadoAgendaNombre = v.EstadoAgendaNombre,
                    TipoVisitaNombre = v.TipoVisitaNombre,
                    TipoVisitaId = v.TipoVisitaId,
                    LatitudInicio = v.Latitud,
                    LongitudInicio = v.Longitud,
                    LatitudFin = v.LatitudFin,
                    LongitudFin = v.LongitudFin,
                    Notas = v.Notas,
                    Resultado = v.Resultado,
                    PersonaContacto = v.PersonaContacto,
                    FirmaBase64 = v.FirmaBase64,
                    EvidenciaFotografica = v.EvidenciaFotografica,
                    DentroGeocerca = v.DentroGeocerca,
                    DistanciaGeocercaMts = v.DistanciaGeocercaMts,
                    DuracionMinutos = v.DuracionMinutos,
                    IsSynced = true,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            await _localRuta.GuardarRutaAsync(ruta, ct);
        }

        private async Task SubirRutaAsync(LocalDbContext db, SyncQueueItem item, CancellationToken ct)
        {
            var ruta = await db.Rutas.FindAsync(new object[] { item.EntityId }, ct);
            if (ruta?.ServerRutaId is null) return;

            switch (ruta.EstadoRutaNombre)
            {
                case "EnCurso":
                    await _rutaApi.IniciarRutaAsync(ruta.ServerRutaId.Value);
                    break;
                case "Completada":
                    await _rutaApi.CompletarRutaAsync(ruta.ServerRutaId.Value);
                    break;
                case "Cancelada":
                    await _rutaApi.CancelarRutaAsync(ruta.ServerRutaId.Value);
                    break;
            }

            ruta.IsSynced = true;
            ruta.UpdatedAt = DateTime.UtcNow;
        }

        private async Task SubirVisitaAsync(LocalDbContext db, SyncQueueItem item, CancellationToken ct)
        {
            var visita = await db.Visitas.FindAsync(new object[] { item.EntityId }, ct);
            if (visita?.ServerVisitaId is null) return;

            if (visita.EstadoAgendaNombre == "Realizada")
            {
                var actividadIds = string.IsNullOrEmpty(visita.ActividadIdsJson)
                    ? new List<Guid>()
                    : JsonSerializer.Deserialize<List<Guid>>(visita.ActividadIdsJson) ?? new List<Guid>();

                await _rutaApi.CompletarVisitaAsync(visita.ServerVisitaId.Value, new CompletarVisitaRequest
                {
                    LatitudFin = visita.LatitudFin,
                    LongitudFin = visita.LongitudFin,
                    Notas = visita.Notas,
                    Resultado = visita.Resultado,
                    PersonaContacto = visita.PersonaContacto,
                    FirmaBase64 = visita.FirmaBase64,
                    EvidenciaFotografica = visita.EvidenciaFotografica,
                    ActividadIds = actividadIds
                });
            }
            else if (visita.EstadoAgendaNombre == "EnCurso")
            {
                await _rutaApi.IniciarVisitaAsync(visita.ServerVisitaId.Value, new IniciarVisitaRequest
                {
                    Latitud = visita.LatitudInicio,
                    Longitud = visita.LongitudInicio
                });
            }

            visita.IsSynced = true;
            visita.UpdatedAt = DateTime.UtcNow;
        }

        private async Task SubirPagoAsync(LocalDbContext db, SyncQueueItem item, CancellationToken ct)
        {
            var pago = await db.Pagos.FindAsync(new object[] { item.EntityId }, ct);
            if (pago?.VisitaLocalId is null) return;

            var visita = await db.Visitas.FindAsync(new object[] { pago.VisitaLocalId.Value }, ct);
            if (visita?.ServerVisitaId is null) return;

            await _rutaApi.RegistrarPagoVisitaAsync(visita.ServerVisitaId.Value, new CreatePagoRequest
            {
                PrestamoId = pago.PrestamoId,
                MontoPagado = pago.MontoPagado,
                MonedaId = pago.MonedaId,
                FechaPago = pago.FechaPago,
                MetodoPagoId = pago.MetodoPagoId,
                NumeroTransaccion = pago.NumeroTransaccion,
                Banco = pago.Banco,
                Notas = pago.Notas,
                AgendaGestionId = visita.ServerVisitaId
            });

            pago.IsSynced = true;
            pago.UpdatedAt = DateTime.UtcNow;
        }
    }
}
