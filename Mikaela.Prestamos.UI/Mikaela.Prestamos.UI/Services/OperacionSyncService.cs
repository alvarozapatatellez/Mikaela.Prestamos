using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;
using System.Net;
using System.Text.Json;

namespace Mikaela.Prestamos.UI.Services
{
    public class OperacionSyncService : IOperacionSyncService
    {
        private readonly IRutaVisitaService _rutaApi;
        private readonly IApiService _api;
        private readonly IPagoService _pagoApi;
        private readonly ILocalRutaVisitaService _localRuta;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IConnectivityMonitor _connectivity;
        private readonly ILogger<OperacionSyncService> _logger;

        public OperacionSyncService(
            IRutaVisitaService rutaApi,
            IApiService api,
            IPagoService pagoApi,
            ILocalRutaVisitaService localRuta,
            IDbContextFactory<LocalDbContext> dbFactory,
            IConnectivityMonitor connectivity,
            ILogger<OperacionSyncService> logger)
        {
            _rutaApi = rutaApi;
            _api = api;
            _pagoApi = pagoApi;
            _localRuta = localRuta;
            _dbFactory = dbFactory;
            _connectivity = connectivity;
            _logger = logger;
        }

        public async Task<OperacionSyncResult> DescargarRutasDelDiaAsync(string gestorId, IProgress<string>? progress = null, CancellationToken ct = default)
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
                var total = rutas.Count;
                for (var i = 0; i < total; i++)
                {
                    var ruta = rutas[i];
                    progress?.Report($"Descargando ruta {i + 1} de {total}...");
                    await GuardarRutaDesdeServidorAsync(ruta, ct);
                    result.Descargadas++;
                    await MaterializarJornadaAsync(ruta, progress, ct);
                }

                await _localRuta.LimpiarJornadasAnterioresAsync(ct);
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

        /// <summary>
        /// Materializa en SQLite el detalle de préstamo y el pago de cada visita de la jornada
        /// actual. Así, imprimir/ver el recibo sigue funcionando sin conexión, tras reiniciar la
        /// sesión o en otro dispositivo, porque ya no depende de la respuesta en memoria.
        /// </summary>
        private async Task MaterializarJornadaAsync(RutaVisitaDto ruta, IProgress<string>? progress, CancellationToken ct)
        {
            var hoy = DateOnly.FromDateTime(DateTime.Now);
            if (ruta.Fecha != hoy)
                return;

            var total = ruta.Visitas.Count;
            for (var i = 0; i < total; i++)
            {
                var visita = ruta.Visitas[i];
                progress?.Report($"Materializando visita {i + 1} de {total}...");

                // Detalle del préstamo (cliente, saldos, mora, plan) por visita.
                if (visita.PrestamoId.HasValue && visita.Prestamo is null)
                {
                    try
                    {
                        await _rutaApi.GetPrestamoDeVisitaAsync(visita.Id);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "No se pudo materializar el préstamo de la visita {VisitaId}", visita.Id);
                    }
                }

                // Pago ya registrado en el servidor, para poder abrir "Ver recibo" offline.
                if (visita.PagoId.HasValue)
                {
                    try
                    {
                        // Si el pago ya quedó materializado en una sincronización anterior, no
                        // volver a llamar al servidor (evita el N+1 repetido en cada sync).
                        var localPago = await _localRuta.GetPagoByIdAsync(visita.PagoId.Value, ct);
                        if (localPago is { ServerPagoId: not null })
                            continue;

                        var pago = await _pagoApi.GetByIdAsync(visita.PagoId.Value);
                        if (pago is null) continue;

                        var localVisita = await _localRuta.GetVisitaByServerIdAsync(visita.Id, ct);
                        if (localVisita is null) continue;

                        await _localRuta.GuardarPagoSincronizadoAsync(localVisita.Id, pago, ct);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "No se pudo materializar el pago de la visita {VisitaId}", visita.Id);
                    }
                }
            }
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
                    bool subio;
                    switch (item.EntityType)
                    {
                        case "Ruta":
                            subio = await SubirRutaAsync(db, item, ct);
                            break;
                        case "Visita":
                            subio = await SubirVisitaAsync(db, item, ct);
                            break;
                        case "Pago":
                            subio = await SubirPagoAsync(db, item, ct);
                            break;
                        case "ClienteProspecto":
                            await SubirClienteProspectoAsync(db, item, ct);
                            subio = true;
                            break;
                        case "RegistroGestion":
                            await SubirRegistroGestionAsync(db, item, ct);
                            subio = true;
                            break;
                        case "SolicitudCredito":
                            await SubirSolicitudCreditoAsync(db, item, ct);
                            subio = true;
                            break;
                        case "CierreDiario":
                            await SubirCierreDiarioAsync(db, item, ct);
                            subio = true;
                            break;
                        default:
                            // Un tipo sin sincronizador debe quedarse en la cola, jamas borrarse:
                            // antes caia al Remove de abajo sin haberse subido y se contaba como
                            // exito, lo que perdia el dato en silencio.
                            throw new InvalidOperationException(
                                $"No hay sincronizador para el tipo '{item.EntityType}'. El item queda en la cola.");
                    }

                    db.SyncQueue.Remove(item);

                    // Pieza local ya no existe o quedó sin Id de servidor: el estado del
                    // servidor la reemplazó al re-descargar rutas, no hay nada que subir.
                    // Se descarta contada y avisada, no reintentando para siempre.
                    if (!subio)
                        result.Descartados++;
                    else
                        result.Subidas++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sincronizando {EntityType} {EntityId}", item.EntityType, item.EntityId);
                    item.RetryCount++;
                    item.ErrorMessage = ex.Message;
                    item.LastAttemptAt = DateTime.UtcNow;
                    result.Errores++;

                    // La pieza local guarda el motivo para que la pantalla donde vive
                    // (Mis Solicitudes, cierre diario, prospectos, trazabilidad) también
                    // muestre por qué esa pieza no subió.
                    await MarcarErrorLocalAsync(db, item.EntityType, item.EntityId, ex.Message, ct);
                }
            }

            await db.SaveChangesAsync(ct);
            result.Success = result.Errores == 0;
            return result;
        }

        private static async Task MarcarErrorLocalAsync(LocalDbContext db, string entityType, Guid entityId, string mensaje, CancellationToken ct)
        {
            var texto = mensaje.Length > 500 ? mensaje[..500] : mensaje;

            switch (entityType)
            {
                case "SolicitudCredito":
                    var solicitud = await db.SolicitudesCreditoLocal.FindAsync(new object[] { entityId }, ct);
                    if (solicitud is not null)
                    {
                        solicitud.ErrorSync = texto;
                        solicitud.UpdatedAt = DateTime.UtcNow;
                    }
                    break;
                case "RegistroGestion":
                    var actividad = await db.ActividadesGestor.FindAsync(new object[] { entityId }, ct);
                    if (actividad is not null)
                    {
                        actividad.ErrorSync = texto;
                        actividad.UpdatedAt = DateTime.UtcNow;
                    }
                    break;
                case "CierreDiario":
                    var cierre = await db.CierresDiarios.FindAsync(new object[] { entityId }, ct);
                    if (cierre is not null)
                    {
                        cierre.ErrorSync = texto;
                        cierre.UpdatedAt = DateTime.UtcNow;
                    }
                    break;
                case "ClienteProspecto":
                    var prospecto = await db.ClientesProspecto.FindAsync(new object[] { entityId }, ct);
                    if (prospecto is not null)
                    {
                        prospecto.ErrorSync = texto;
                        prospecto.UpdatedAt = DateTime.UtcNow;
                    }
                    break;
            }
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

        /// <summary>Sube el estado local de la ruta. Devuelve false si la pieza ya no es subible (se descarta).</summary>
        private async Task<bool> SubirRutaAsync(LocalDbContext db, SyncQueueItem item, CancellationToken ct)
        {
            var ruta = await db.Rutas.FindAsync(new object[] { item.EntityId }, ct);
            if (ruta is null)
            {
                _logger.LogWarning("Ruta local {EntityId} ya no existe; el item se descarta", item.EntityId);
                return false;
            }

            if (ruta.ServerRutaId is null)
            {
                _logger.LogWarning("Ruta local {EntityId} quedó sin Id del servidor; el item se descarta", item.EntityId);
                return false;
            }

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
            return true;
        }

        /// <summary>Sube el estado local de la visita. Devuelve false si la pieza ya no es subible (se descarta).</summary>
        private async Task<bool> SubirVisitaAsync(LocalDbContext db, SyncQueueItem item, CancellationToken ct)
        {
            var visita = await db.Visitas.FindAsync(new object[] { item.EntityId }, ct);
            if (visita is null)
            {
                _logger.LogWarning("Visita local {EntityId} ya no existe; el item se descarta", item.EntityId);
                return false;
            }

            if (visita.ServerVisitaId is null)
            {
                _logger.LogWarning("Visita local {EntityId} quedó sin Id del servidor; el item se descarta", item.EntityId);
                return false;
            }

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
            else
            {
                // Estados sin acción de subida (p. ej. Cancelada, que no tiene endpoint):
                // fallar los mantiene visibles en la cola en lugar de descartar el cambio.
                throw new InvalidOperationException(
                    $"La visita está en estado '{visita.EstadoAgendaNombre}' y no tiene acción de sincronización; el item queda en la cola");
            }

            visita.IsSynced = true;
            visita.UpdatedAt = DateTime.UtcNow;
            return true;
        }

        /// <summary>Sube el pago local. Devuelve false si la pieza ya no es subible (se descarta).</summary>
        private async Task<bool> SubirPagoAsync(LocalDbContext db, SyncQueueItem item, CancellationToken ct)
        {
            var pago = await db.Pagos.FindAsync(new object[] { item.EntityId }, ct);
            if (pago is null)
            {
                _logger.LogWarning("Pago local {EntityId} ya no existe; el item se descarta", item.EntityId);
                return false;
            }

            if (pago.VisitaLocalId is null)
            {
                _logger.LogWarning("Pago local {EntityId} quedó sin visita asociada; el item se descarta", item.EntityId);
                return false;
            }

            var visita = await db.Visitas.FindAsync(new object[] { pago.VisitaLocalId.Value }, ct);
            if (visita is null)
            {
                _logger.LogWarning("La visita del pago {EntityId} ya no existe; el item se descarta", item.EntityId);
                return false;
            }

            if (visita.ServerVisitaId is null)
            {
                _logger.LogWarning("La visita del pago {EntityId} quedó sin Id del servidor; el item se descarta", item.EntityId);
                return false;
            }

            var creado = await _rutaApi.RegistrarPagoVisitaAsync(visita.ServerVisitaId.Value, new CreatePagoRequest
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

            // Conservar el Id real del pago en el servidor para poder abrir el recibo
            // (GetByIdAsync) después de la sincronización, además del recibo y los nombres
            // que el servidor resolvió, para que el ticket local quede completo.
            if (creado?.Pago is { } pagoServer)
            {
                if (pagoServer.Id != Guid.Empty)
                    pago.ServerPagoId = pagoServer.Id;
                pago.NumeroRecibo = pagoServer.NumeroRecibo;
                pago.MetodoPagoNombre = pagoServer.MetodoPagoNombre;
                pago.MonedaCodigo = pagoServer.MonedaCodigo;
            }

            pago.IsSynced = true;
            pago.UpdatedAt = DateTime.UtcNow;
            return true;
        }

        private async Task SubirRegistroGestionAsync(LocalDbContext db, SyncQueueItem item, CancellationToken ct)
        {
            var actividad = await db.ActividadesGestor.FindAsync(new object[] { item.EntityId }, ct)
                ?? throw new InvalidOperationException("La actividad local no existe; el item queda en la cola");

            var creado = await _api.PostAsync<RegistroGestionDto>("registrosgestion", new CreateRegistroGestionRequest
            {
                GestionCobranzaId = actividad.GestionCobranzaId,
                GestionClienteId = actividad.GestionClienteId,
                AgendaGestionId = actividad.AgendaGestionId,
                TipoGestionId = actividad.TipoGestionId,
                TipoGestionNombre = string.IsNullOrWhiteSpace(actividad.TipoGestionNombre) ? null : actividad.TipoGestionNombre,
                FechaGestion = actividad.FechaGestion,
                FechaInicio = actividad.FechaInicio,
                Resultado = actividad.Resultado,
                Notas = actividad.Notas,
                PersonaContacto = actividad.PersonaContacto,
                FirmaBase64 = actividad.FirmaBase64,
                EvidenciaFotografica = actividad.EvidenciaFotografica,
                Latitud = actividad.Latitud,
                Longitud = actividad.Longitud,
            });

            if (creado is null)
                throw new InvalidOperationException("El servidor no confirmó el registro de la actividad");

            actividad.IsSynced = true;
            actividad.ErrorSync = null;
            actividad.UpdatedAt = DateTime.UtcNow;
        }

        private async Task SubirClienteProspectoAsync(LocalDbContext db, SyncQueueItem item, CancellationToken ct)
        {
            var prospecto = await db.ClientesProspecto.FindAsync(new object[] { item.EntityId }, ct);
            if (prospecto is null) return;

            ClienteDto creado;
            try
            {
                creado = await _api.PostAsync<ClienteDto>("clientes", new CreateClienteRequest
                {
                    NombreCompleto = prospecto.NombreCompleto,
                    TipoDocumentoId = prospecto.TipoDocumentoId ?? Guid.Empty,
                    NumeroDocumento = prospecto.NumeroDocumento,
                    TipoPersonaId = prospecto.TipoPersonaId ?? Guid.Empty,
                    Email = prospecto.Email,
                    Telefono = prospecto.Telefono,
                    Direccion = prospecto.Direccion,
                    Latitud = prospecto.Latitud,
                    Longitud = prospecto.Longitud,
                    EsNacional = prospecto.EsNacional,
                });
            }
            catch (ApiStatusException<ClienteDto> ex) when (ex.StatusCode == HttpStatusCode.Conflict)
            {
                // Reconciliación idempotente: un cliente con el mismo documento ya existe.
                // Vincular el prospecto al cliente existente en lugar de reintentar indefinidamente.
                creado = ex.Data
                    ?? throw new InvalidOperationException("El servidor reportó un cliente duplicado pero no devolvió sus datos");
            }

            if (creado is null)
                throw new InvalidOperationException("El servidor no confirmó la creación del cliente");

            prospecto.ServerClienteId = creado.Id;
            prospecto.Estado = "Sincronizado";
            prospecto.IsSynced = true;
            prospecto.ErrorSync = null;
            prospecto.UpdatedAt = DateTime.UtcNow;
        }

        private async Task SubirSolicitudCreditoAsync(LocalDbContext db, SyncQueueItem item, CancellationToken ct)
        {
            var solicitud = await db.SolicitudesCreditoLocal.FindAsync(new object[] { item.EntityId }, ct);
            if (solicitud is null) return;

            var request = new CreateSolicitudCreditoRequest
            {
                TipoOperacion = solicitud.TipoOperacion,
                ClienteId = solicitud.ClienteId,
                PrestamoId = solicitud.PrestamoId,
                NombreSolicitante = solicitud.NombreSolicitante,
                TipoDocumentoId = solicitud.TipoDocumentoId,
                NumeroDocumento = solicitud.NumeroDocumento,
                Direccion = solicitud.Direccion,
                Telefono = solicitud.Telefono,
                Email = solicitud.Email,
                EstadoCivil = solicitud.EstadoCivil,
                TiempoResidencia = solicitud.TiempoResidencia,
                Latitud = solicitud.Latitud,
                Longitud = solicitud.Longitud,
                NombreConyugue = solicitud.NombreConyugue,
                TelefonoConyugue = solicitud.TelefonoConyugue,
                TieneNegocio = solicitud.TieneNegocio,
                NombreNegocio = solicitud.NombreNegocio,
                AntiguedadNegocioMeses = solicitud.AntiguedadNegocioMeses,
                DireccionNegocio = solicitud.DireccionNegocio,
                TelefonoNegocio = solicitud.TelefonoNegocio,
                LatitudNegocio = solicitud.LatitudNegocio,
                LongitudNegocio = solicitud.LongitudNegocio,
                EsAsalariado = solicitud.EsAsalariado,
                Empleador = solicitud.Empleador,
                Puesto = solicitud.Puesto,
                AntiguedadEmpleoMeses = solicitud.AntiguedadEmpleoMeses,
                SalarioMensual = solicitud.SalarioMensual,
                TelefonoEmpleo = solicitud.TelefonoEmpleo,
                DiaCobro = solicitud.DiaCobro,
                MontoSolicitado = solicitud.MontoSolicitado,
                TipoCuotaId = solicitud.TipoCuotaId,
                Plazo = solicitud.Plazo,
                TasaInteres = solicitud.TasaInteres,
                TipoTasa = solicitud.TipoTasa,
                MetodoInteres = solicitud.MetodoInteres,
                FrecuenciaPago = solicitud.FrecuenciaPago,
                FechaInicioEstimada = solicitud.FechaInicioEstimada,
                DiasExcluidosJson = solicitud.DiasExcluidosJson,
                DiasEspecificosJson = solicitud.DiasEspecificosJson,
                MonedaId = solicitud.MonedaId,
                TipoPrestamoId = solicitud.TipoPrestamoId,
                GestorId = solicitud.GestorId,
                FirmaBase64 = solicitud.FirmaBase64,
            };

            try
            {
                if (!string.IsNullOrWhiteSpace(solicitud.BienesGarantiaJson))
                    request.BienesGarantia = JsonSerializer.Deserialize<List<BienGarantiaDto>>(solicitud.BienesGarantiaJson) ?? new();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudieron deserializar los bienes de garantía de la solicitud local {SolicitudId}", solicitud.Id);
            }

            try
            {
                if (!string.IsNullOrWhiteSpace(solicitud.DocumentosJson))
                    request.Documentos = JsonSerializer.Deserialize<List<SolicitudDocumentoDto>>(solicitud.DocumentosJson) ?? new();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudieron deserializar los documentos de la solicitud local {SolicitudId}", solicitud.Id);
            }

            var creado = await _api.PostAsync<SolicitudCreditoDto>("solicitudescredito", request);

            if (creado is null)
                throw new InvalidOperationException("El servidor no confirmó la creación de la solicitud");

            solicitud.ServerSolicitudId = creado.Id;
            solicitud.CodigoSolicitud = creado.CodigoSolicitud;
            solicitud.Estado = "Sincronizado";
            solicitud.IsSynced = true;
            solicitud.ErrorSync = null;
            solicitud.UpdatedAt = DateTime.UtcNow;
        }

        private async Task SubirCierreDiarioAsync(LocalDbContext db, SyncQueueItem item, CancellationToken ct)
        {
            var cierre = await db.CierresDiarios.FindAsync(new object[] { item.EntityId }, ct);
            if (cierre is null) return;

            var creado = await _api.PostAsync<CierreDiarioDto>("cierresdiarios", new UpsertCierreDiarioRequest
            {
                GestorId = cierre.GestorId,
                FechaCierre = cierre.FechaCierre,
                MontoRecaudado = cierre.MontoRecaudado,
                MontoPrestado = cierre.MontoPrestado,
                Diferencia = cierre.Diferencia,
                CantidadCobros = cierre.CantidadCobros,
                CantidadGestiones = cierre.CantidadGestiones,
                CantidadSolicitudes = cierre.CantidadSolicitudes,
                CantidadCaptaciones = cierre.CantidadCaptaciones,
                CantidadDesembolsos = cierre.CantidadDesembolsos,
                Observaciones = cierre.Observaciones,
                Estado = cierre.Estado,
            });

            if (creado is null)
                throw new InvalidOperationException("El servidor no confirmó el cierre diario");

            cierre.ServerCierreId = creado.Id;
            cierre.IsSynced = true;
            cierre.ErrorSync = null;
            cierre.UpdatedAt = DateTime.UtcNow;
        }
    }
}
