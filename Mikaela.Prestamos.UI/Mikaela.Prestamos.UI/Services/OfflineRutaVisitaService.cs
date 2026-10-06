using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;
using System.Text.Json;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Decorador de IRutaVisitaService para MAUI. Decide si ejecutar contra la API (online)
    /// o contra SQLite (offline), manteniendo la misma interfaz que usan las páginas compartidas.
    /// </summary>
    public class OfflineRutaVisitaService : IRutaVisitaService
    {
        private readonly RutaVisitaService _api;
        private readonly ILocalRutaVisitaService _local;
        private readonly IConnectivityMonitor _connectivity;
        private readonly IGeolocationService _geo;
        private readonly IAuthService _auth;

        public OfflineRutaVisitaService(
            RutaVisitaService api,
            ILocalRutaVisitaService local,
            IConnectivityMonitor connectivity,
            IGeolocationService geo,
            IAuthService auth)
        {
            _api = api;
            _local = local;
            _connectivity = connectivity;
            _geo = geo;
            _auth = auth;
        }

        public async Task<List<RutaVisitaDto>> GetAllAsync(DateOnly? fecha = null)
        {
            if (_connectivity.IsOnline)
            {
                var rutas = await _api.GetAllAsync(fecha);
                foreach (var r in rutas) await _local.GuardarRutaDesdeDtoAsync(r);
                return rutas;
            }

            var user = await _auth.GetCurrentUserAsync();
            var locales = await _local.GetRutasByGestorAsync(user?.UserId.ToString() ?? string.Empty);
            return locales.Select(RutaVisitaLocalMapper.ToDto).ToList();
        }

        public async Task<List<RutaVisitaDto>> GetByGestorAsync(string gestorId)
        {
            if (_connectivity.IsOnline)
            {
                var rutas = await _api.GetByGestorAsync(gestorId);
                foreach (var r in rutas) await _local.GuardarRutaDesdeDtoAsync(r);
                return rutas;
            }

            var locales = await _local.GetRutasByGestorAsync(gestorId);
            return locales.Select(RutaVisitaLocalMapper.ToDto).ToList();
        }

        public async Task<List<RutaVisitaDto>> GetByFechaAsync(DateOnly fecha)
        {
            if (_connectivity.IsOnline)
            {
                var rutas = await _api.GetByFechaAsync(fecha);
                foreach (var r in rutas) await _local.GuardarRutaDesdeDtoAsync(r);
                return rutas;
            }

            var user = await _auth.GetCurrentUserAsync();
            var locales = await _local.GetRutasByGestorAsync(user?.UserId.ToString() ?? string.Empty);
            return locales
                .Where(r => r.Fecha == fecha)
                .Select(RutaVisitaLocalMapper.ToDto)
                .ToList();
        }

        public async Task<RutaVisitaDto?> GetByIdAsync(Guid id)
        {
            // Intentar encontrar local primero (por id local o server id)
            var local = await _local.GetRutaByIdAsync(id);
            local ??= await _local.GetRutaByServerIdAsync(id);

            if (_connectivity.IsOnline)
            {
                try
                {
                    var serverId = local?.ServerRutaId ?? id;
                    var dto = await _api.GetByIdAsync(serverId);
                    if (dto is not null)
                    {
                        await _local.GuardarRutaDesdeDtoAsync(dto);
                        return dto;
                    }
                }
                catch
                {
                    // fallback a local
                }
            }

            return local is not null ? RutaVisitaLocalMapper.ToDto(local) : null;
        }

        public Task<RutaVisitaDto?> CreateAsync(CreateRutaVisitaRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("No se pueden crear rutas sin conexión a internet.");
            return _api.CreateAsync(request);
        }

        public async Task<bool> IniciarRutaAsync(Guid id)
        {
            var local = await _local.GetRutaByIdAsync(id) ?? await _local.GetRutaByServerIdAsync(id);
            var serverId = local?.ServerRutaId ?? id;

            if (_connectivity.IsOnline)
            {
                var ok = await _api.IniciarRutaAsync(serverId);
                if (ok && local is not null)
                    await _local.IniciarRutaAsync(local.Id);
                return ok;
            }

            if (local is null)
                throw new InvalidOperationException("Ruta no encontrada en el dispositivo.");

            await _local.IniciarRutaAsync(local.Id);
            return true;
        }

        public async Task<bool> CompletarRutaAsync(Guid id)
        {
            var local = await _local.GetRutaByIdAsync(id) ?? await _local.GetRutaByServerIdAsync(id);
            var serverId = local?.ServerRutaId ?? id;

            if (_connectivity.IsOnline)
            {
                var ok = await _api.CompletarRutaAsync(serverId);
                if (ok && local is not null)
                    await _local.CompletarRutaAsync(local.Id);
                return ok;
            }

            if (local is null)
                throw new InvalidOperationException("Ruta no encontrada en el dispositivo.");

            await _local.CompletarRutaAsync(local.Id);
            return true;
        }

        public async Task<bool> CancelarRutaAsync(Guid id)
        {
            var local = await _local.GetRutaByIdAsync(id) ?? await _local.GetRutaByServerIdAsync(id);
            var serverId = local?.ServerRutaId ?? id;

            if (_connectivity.IsOnline)
            {
                var ok = await _api.CancelarRutaAsync(serverId);
                if (ok && local is not null)
                    await _local.CancelarRutaAsync(local.Id);
                return ok;
            }

            if (local is null)
                throw new InvalidOperationException("Ruta no encontrada en el dispositivo.");

            await _local.CancelarRutaAsync(local.Id);
            return true;
        }

        public async Task<AgendaGestionDto?> IniciarVisitaAsync(Guid agendaId, IniciarVisitaRequest request)
        {
            var localVisita = await _local.GetVisitaByIdAsync(agendaId)
            ?? (await _local.GetVisitasPendientesSyncAsync()).FirstOrDefault(v => v.ServerVisitaId == agendaId)
            ?? await _local.GetVisitaByServerIdAsync(agendaId);

            var serverId = localVisita?.ServerVisitaId ?? agendaId;

            if (_connectivity.IsOnline)
            {
                var dto = await _api.IniciarVisitaAsync(serverId, request);
                if (dto is not null && localVisita is not null)
                {
                    var pos = request.Latitud.HasValue && request.Longitud.HasValue
                        ? new GeoPosition { Latitude = request.Latitud.Value, Longitude = request.Longitud.Value }
                        : null;
                    await _local.IniciarVisitaAsync(localVisita.Id, pos);
                }
                return dto;
            }

            if (localVisita is null)
                throw new InvalidOperationException("Visita no encontrada en el dispositivo.");

            var geo = request.Latitud.HasValue && request.Longitud.HasValue
                ? new GeoPosition { Latitude = request.Latitud.Value, Longitude = request.Longitud.Value }
                : await _geo.GetCurrentPositionAsync();

            await _local.IniciarVisitaAsync(localVisita.Id, geo);
            return RutaVisitaLocalMapper.ToDto(localVisita);
        }

        public async Task<AgendaGestionDto?> CompletarVisitaAsync(Guid agendaId, CompletarVisitaRequest request)
        {
            var localVisita = await _local.GetVisitaByIdAsync(agendaId)
                ?? (await _local.GetVisitasPendientesSyncAsync()).FirstOrDefault(v => v.ServerVisitaId == agendaId)
                ?? await _local.GetVisitaByServerIdAsync(agendaId);

            var serverId = localVisita?.ServerVisitaId ?? agendaId;

            if (_connectivity.IsOnline)
            {
                var dto = await _api.CompletarVisitaAsync(serverId, request);
                if (dto is not null && localVisita is not null)
                {
                    await _local.CompletarVisitaAsync(localVisita.Id, new CompletarVisitaLocalData
                    {
                        PosicionFin = request.LatitudFin.HasValue && request.LongitudFin.HasValue
                            ? new GeoPosition { Latitude = request.LatitudFin.Value, Longitude = request.LongitudFin.Value }
                            : null,
                        Notas = request.Notas,
                        Resultado = request.Resultado,
                        PersonaContacto = request.PersonaContacto,
                        FirmaBase64 = request.FirmaBase64,
                        EvidenciaFotografica = request.EvidenciaFotografica,
                        ActividadIds = request.ActividadIds
                    });
                }
                return dto;
            }

            if (localVisita is null)
                throw new InvalidOperationException("Visita no encontrada en el dispositivo.");

            var geoFin = request.LatitudFin.HasValue && request.LongitudFin.HasValue
                ? new GeoPosition { Latitude = request.LatitudFin.Value, Longitude = request.LongitudFin.Value }
                : await _geo.GetCurrentPositionAsync();

            await _local.CompletarVisitaAsync(localVisita.Id, new CompletarVisitaLocalData
            {
                PosicionFin = geoFin,
                Notas = request.Notas,
                Resultado = request.Resultado,
                PersonaContacto = request.PersonaContacto,
                FirmaBase64 = request.FirmaBase64,
                EvidenciaFotografica = request.EvidenciaFotografica,
                ActividadIds = request.ActividadIds
            });

            return RutaVisitaLocalMapper.ToDto(localVisita);
        }

        public Task<AgendaGestionDto?> RegistrarActividadAsync(Guid agendaId, RegistrarActividadVisitaRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Las actividades adicionales requieren conexión en este momento.");
            return _api.RegistrarActividadAsync(agendaId, request);
        }

        public Task<AgendaGestionDto?> RegistrarGeorreferenciaAsync(Guid agendaId, GeorreferenciaVisitaRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("La actualización de la ubicación del cliente requiere conexión en este momento.");
            return _api.RegistrarGeorreferenciaAsync(agendaId, request);
        }

        public Task<AgendaGestionDto?> MaterializarDesembolsoAsync(Guid agendaId, DesembolsoVisitaRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Los desembolsos requieren conexión en este momento.");
            return _api.MaterializarDesembolsoAsync(agendaId, request);
        }

        public Task<AgendaGestionDto?> CrearSolicitudCreditoAsync(Guid agendaId, SolicitudCreditoVisitaRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Las solicitudes de crédito requieren conexión en este momento.");
            return _api.CrearSolicitudCreditoAsync(agendaId, request);
        }

        public async Task<bool> ConfirmarVisitaAsync(Guid agendaId)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Confirmar visita requiere conexión en este momento.");
            return await _api.ConfirmarVisitaAsync(agendaId);
        }

        public async Task<PagoResultDto?> RegistrarPagoVisitaAsync(Guid agendaId, CreatePagoRequest request)
        {            var localVisita = await _local.GetVisitaByIdAsync(agendaId)
                ?? (await _local.GetVisitasPendientesSyncAsync()).FirstOrDefault(v => v.ServerVisitaId == agendaId)
                ?? await _local.GetVisitaByServerIdAsync(agendaId);
            var serverId = localVisita?.ServerVisitaId ?? agendaId;

            if (_connectivity.IsOnline)
            {
                var result = await _api.RegistrarPagoVisitaAsync(serverId, request);
                if (result?.Pago is not null && localVisita is not null)
                {
                    // Copia local YA sincronizada (el pago existe en el servidor): vincularla a la
                    // visita, guardar el recibo real y NO reencolarla pendiente (evita duplicados).
                    try { await _local.GuardarPagoSincronizadoAsync(localVisita.Id, result.Pago); }
                    catch { }
                }
                return result;
            }

            if (localVisita is null)
                throw new InvalidOperationException("Visita no encontrada en el dispositivo.");

            var idempotencyKey = $"OFFLINE-{localVisita.Id:N}-{DateTime.UtcNow:yyyyMMddHHmmss}";
            var pagoLocal = new PagoLocal
            {
                Id = Guid.NewGuid(),
                PrestamoId = request.PrestamoId,
                MontoPagado = request.MontoPagado,
                MonedaId = request.MonedaId,
                FechaPago = request.FechaPago,
                MetodoPagoId = request.MetodoPagoId,
                NumeroTransaccion = request.NumeroTransaccion,
                Banco = request.Banco,
                Notas = request.Notas,
                IdempotencyKey = idempotencyKey,
                IsSynced = false
            };

            await _local.GuardarPagoAsync(localVisita.Id, pagoLocal);

            // Corte offline simple: marca la primera cuota impaga como Pagada y recalcula el estado localmente.
            var prestamoLocal = localVisita.PrestamoId.HasValue
                ? await _local.MarcarCuotaPagadaOfflineAsync(localVisita.PrestamoId.Value)
                : null;

            return new PagoResultDto
            {
                Pago = new PagoDto
                {
                    Id = pagoLocal.Id,
                    PrestamoId = request.PrestamoId,
                    MontoPagado = request.MontoPagado,
                    MonedaId = request.MonedaId,
                    FechaPago = request.FechaPago,
                    MetodoPagoId = request.MetodoPagoId,
                    NumeroTransaccion = request.NumeroTransaccion,
                    Banco = request.Banco,
                    Notas = request.Notas,
                    NumeroRecibo = idempotencyKey
                },
                NuevoSaldoPendiente = prestamoLocal?.SaldoPendiente ?? 0,
                NuevoSaldoCapital = prestamoLocal?.SaldoCapital ?? 0
            };
        }

        public async Task<ReciboPagoResultDto?> GetReciboDeVisitaAsync(Guid agendaId, Guid pagoId)
        {
            if (!_connectivity.IsOnline)
                return null;
            return await _api.GetReciboDeVisitaAsync(agendaId, pagoId);
        }

        public async Task<List<RutaCobroSugeridaDto>> ObtenerPendientesCobroAsync(DateOnly fecha)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("La consulta de pendientes requiere conexión.");
            return await _api.ObtenerPendientesCobroAsync(fecha);
        }

        public async Task<PrestamoDetalleDto?> GetPrestamoDeVisitaAsync(Guid agendaId)
        {
            var localVisita = await _local.GetVisitaByIdAsync(agendaId)
                ?? await _local.GetVisitaByServerIdAsync(agendaId);

            if (_connectivity.IsOnline)
            {
                var serverId = localVisita?.ServerVisitaId ?? agendaId;
                var dto = await _api.GetPrestamoDeVisitaAsync(serverId);
                if (dto is not null && dto.PlanPagos is { Count: > 0 })
                {
                    // Refrescar el caché local nunca debe impedir devolver el detalle
                    // (puede chocar con la sincronización de fondo sobre las mismas filas).
                    try
                    {
                        await _local.GuardarPrestamoAsync(PrestamoLocalMapper.FromDto(dto));
                    }
                    catch
                    {
                    }
                }
                return dto;
            }

            if (localVisita?.PrestamoId is null)
                return null;

            var local = await _local.GetPrestamoByServerIdAsync(localVisita.PrestamoId.Value);
            return local is null ? null : PrestamoLocalMapper.ToDetalleDto(local);
        }

        public async Task<List<RutaVisitaDto>?> GenerarRutasCobroAsync(DateOnly fecha)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Generar rutas requiere conexión.");
            return await _api.GenerarRutasCobroAsync(fecha);
        }

        public Task<List<PagoHistorialDto>> GetPagosRealizadosAsync(Guid? clienteId = null, DateTime? desde = null, DateTime? hasta = null)
        {
            // La pagina del historico de pagos es solo online a proposito: el gestor debe ver
            // el historico completo del servidor, no la copia local, asi que aqui no hay rama
            // offline. La pagina ya bloquea la llamada cuando no hay conexion.
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("El histórico de pagos requiere conexión.");

            return _api.GetPagosRealizadosAsync(clienteId, desde, hasta);
        }
    }
}
