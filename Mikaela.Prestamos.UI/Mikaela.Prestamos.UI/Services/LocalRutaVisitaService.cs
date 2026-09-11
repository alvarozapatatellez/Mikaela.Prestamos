using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using System.Text.Json;

namespace Mikaela.Prestamos.UI.Services
{
    public class LocalRutaVisitaService : ILocalRutaVisitaService
    {
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IGeolocationService _geo;

        public LocalRutaVisitaService(IDbContextFactory<LocalDbContext> dbFactory, IGeolocationService geo)
        {
            _dbFactory = dbFactory;
            _geo = geo;
        }

        public async Task<List<RutaLocal>> GetRutasByGestorAsync(string gestorId, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.Rutas
                .AsNoTracking()
                .Include(r => r.Visitas)
                .ThenInclude(v => v.Pago)
                .Where(r => r.GestorId == gestorId)
                .OrderByDescending(r => r.Fecha)
                .ToListAsync(ct);
        }

        public async Task<RutaLocal?> GetRutaByIdAsync(Guid id, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.Rutas
                .Include(r => r.Visitas)
                .ThenInclude(v => v.Pago)
                .FirstOrDefaultAsync(r => r.Id == id, ct);
        }

        public async Task<RutaLocal?> GetRutaByServerIdAsync(Guid serverId, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.Rutas
                .Include(r => r.Visitas)
                .ThenInclude(v => v.Pago)
                .FirstOrDefaultAsync(r => r.ServerRutaId == serverId, ct);
        }

        public async Task GuardarRutaDesdeDtoAsync(RutaVisitaDto dto, CancellationToken ct = default)
        {
            var existing = await GetRutaByServerIdAsync(dto.Id, ct);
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

            await GuardarRutaAsync(ruta, ct);

            foreach (var v in dto.Visitas.Where(v => v.Prestamo is not null))
            {
                await GuardarPrestamoAsync(PrestamoLocalMapper.FromDto(v.Prestamo!), ct);
            }
        }

        public async Task GuardarRutaAsync(RutaLocal ruta, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var existing = await db.Rutas.FirstOrDefaultAsync(r => r.Id == ruta.Id, ct);
            if (existing is null)
                db.Rutas.Add(ruta);
            else
                db.Entry(existing).CurrentValues.SetValues(ruta);

            var idsServidor = ruta.Visitas
                .Select(v => v.ServerVisitaId)
                .Where(v => v.HasValue)
                .Select(v => v!.Value)
                .Distinct()
                .ToList();

            var existentes = idsServidor.Count > 0
                ? await db.Visitas
                    .Include(v => v.Pago)
                    .Where(v => v.ServerVisitaId.HasValue && idsServidor.Contains(v.ServerVisitaId!.Value))
                    .ToListAsync(ct)
                : new List<VisitaLocal>();

            foreach (var visitaDto in ruta.Visitas)
            {
                if (!visitaDto.ServerVisitaId.HasValue)
                {
                    db.Visitas.Add(visitaDto);
                    continue;
                }

                var servidorId = visitaDto.ServerVisitaId.Value;
                var grupo = existentes.Where(v => v.ServerVisitaId == servidorId).ToList();

                // Conservar la copia más valiosa: con pago local, con cambios locales pendientes,
                // o la más reciente. Las demás copias (triplicadas por descargas repetidas) se eliminan.
                var conservar = grupo.FirstOrDefault(v => v.Pago is not null)
                            ?? grupo.FirstOrDefault(v => !v.IsSynced)
                            ?? grupo.OrderByDescending(v => v.UpdatedAt).FirstOrDefault();

                if (conservar is null)
                {
                    db.Visitas.Add(visitaDto);
                    continue;
                }

                foreach (var dup in grupo.Where(v => v.Id != conservar.Id))
                {
                    if (dup.Pago is null && dup.IsSynced)
                        db.Visitas.Remove(dup);
                }

                // Mantener la clave local de la copia conservada para no romper el vínculo con su pago.
                visitaDto.Id = conservar.Id;
                visitaDto.RutaLocalId = conservar.RutaLocalId;

                var estLocal = conservar.EstadoAgendaNombre;
                var fechaInicioLocal = conservar.FechaInicio;
                var fechaFinLocal = conservar.FechaFin;
                var fechaRealizadaLocal = conservar.FechaRealizada;
                var latInicioLocal = conservar.LatitudInicio;
                var lonInicioLocal = conservar.LongitudInicio;
                var latFinLocal = conservar.LatitudFin;
                var lonFinLocal = conservar.LongitudFin;
                var notasLocal = conservar.Notas;
                var resultadoLocal = conservar.Resultado;
                var personaLocal = conservar.PersonaContacto;
                var firmaLocal = conservar.FirmaBase64;
                var evidenciaLocal = conservar.EvidenciaFotografica;
                var dentroGeocercaLocal = conservar.DentroGeocerca;
                var distanciaLocal = conservar.DistanciaGeocercaMts;
                var duracionLocal = conservar.DuracionMinutos;

                db.Entry(conservar).CurrentValues.SetValues(visitaDto);

                // No pisar lo que el gestor tiene registrado localmente y aún no se subió.
                if (!conservar.IsSynced && estLocal is not null)
                {
                    conservar.EstadoAgendaNombre = estLocal;
                    conservar.FechaInicio = fechaInicioLocal;
                    conservar.FechaFin = fechaFinLocal;
                    conservar.FechaRealizada = fechaRealizadaLocal;
                    conservar.LatitudInicio = latInicioLocal;
                    conservar.LongitudInicio = lonInicioLocal;
                    conservar.LatitudFin = latFinLocal;
                    conservar.LongitudFin = lonFinLocal;
                    conservar.Notas = notasLocal;
                    conservar.Resultado = resultadoLocal;
                    conservar.PersonaContacto = personaLocal;
                    conservar.FirmaBase64 = firmaLocal;
                    conservar.EvidenciaFotografica = evidenciaLocal;
                    conservar.DentroGeocerca = dentroGeocercaLocal;
                    conservar.DistanciaGeocercaMts = distanciaLocal;
                    conservar.DuracionMinutos = duracionLocal;
                    conservar.IsSynced = false;
                    conservar.UpdatedAt = DateTime.UtcNow;
                }
            }

            await db.SaveChangesAsync(ct);
        }

        public async Task IniciarRutaAsync(Guid rutaLocalId, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var ruta = await db.Rutas.FindAsync(new object[] { rutaLocalId }, ct);
            if (ruta is null) throw new InvalidOperationException("Ruta no encontrada");
            if (ruta.EstadoRutaNombre != "Programada")
                throw new InvalidOperationException("La ruta ya fue iniciada o finalizada");

            ruta.EstadoRutaNombre = "EnCurso";
            ruta.UpdatedAt = DateTime.UtcNow;
            ruta.IsSynced = false;
            await db.SaveChangesAsync(ct);

            await EnqueueAsync(db, "Ruta", ruta.Id, "Update", priority: 2);
        }

        public async Task CompletarRutaAsync(Guid rutaLocalId, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var ruta = await db.Rutas.Include(r => r.Visitas).FirstOrDefaultAsync(r => r.Id == rutaLocalId, ct);
            if (ruta is null) throw new InvalidOperationException("Ruta no encontrada");

            ruta.EstadoRutaNombre = "Completada";
            ruta.UpdatedAt = DateTime.UtcNow;
            ruta.IsSynced = false;
            await db.SaveChangesAsync(ct);

            await EnqueueAsync(db, "Ruta", ruta.Id, "Update", priority: 2);
        }

        public async Task CancelarRutaAsync(Guid rutaLocalId, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var ruta = await db.Rutas.FindAsync(new object[] { rutaLocalId }, ct);
            if (ruta is null) throw new InvalidOperationException("Ruta no encontrada");

            ruta.EstadoRutaNombre = "Cancelada";
            ruta.UpdatedAt = DateTime.UtcNow;
            ruta.IsSynced = false;
            await db.SaveChangesAsync(ct);

            await EnqueueAsync(db, "Ruta", ruta.Id, "Update", priority: 2);
        }

        public async Task<VisitaLocal?> GetVisitaByIdAsync(Guid id, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.Visitas
                .Include(v => v.Pago)
                .FirstOrDefaultAsync(v => v.Id == id, ct);
        }

        public async Task<VisitaLocal?> GetVisitaByServerIdAsync(Guid serverVisitaId, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.Visitas
                .Include(v => v.Pago)
                .FirstOrDefaultAsync(v => v.ServerVisitaId == serverVisitaId, ct);
        }

        public async Task GuardarPrestamoAsync(PrestamoLocal prestamo, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var existing = await db.PrestamosLocal
                .Include(p => p.Cuotas)
                .FirstOrDefaultAsync(p => p.ServerPrestamoId == prestamo.ServerPrestamoId, ct);

            if (existing is null)
            {
                prestamo.Id = Guid.NewGuid();
                foreach (var cuota in prestamo.Cuotas)
                {
                    cuota.Id = Guid.NewGuid();
                    cuota.PrestamoLocalId = prestamo.Id;
                }
                db.PrestamosLocal.Add(prestamo);
            }
            else
            {
                // Conservar cuotas marcadas Pagada localmente (offline) que el servidor aún ve pendientes.
                var pagadasLocales = existing.Cuotas
                    .Where(c => c.EstadoCuotaNombre == "Pagada")
                    .Select(c => c.NumeroCuota)
                    .ToHashSet();

                existing.Codigo = prestamo.Codigo;
                existing.ClienteId = prestamo.ClienteId;
                existing.ClienteNombre = prestamo.ClienteNombre;
                existing.ClienteDocumento = prestamo.ClienteDocumento;
                existing.ClienteTelefono = prestamo.ClienteTelefono;
                existing.ClienteDireccion = prestamo.ClienteDireccion;
                existing.TipoPrestamoNombre = prestamo.TipoPrestamoNombre;
                existing.FechaDesembolso = prestamo.FechaDesembolso;
                existing.FechaVencimiento = prestamo.FechaVencimiento;
                existing.SaldoPendiente = prestamo.SaldoPendiente;
                existing.SaldoCapital = prestamo.SaldoCapital;
                existing.EstadoNombre = prestamo.EstadoNombre;
                existing.MonedaSimbolo = prestamo.MonedaSimbolo;
                existing.IsSynced = true;
                existing.UpdatedAt = DateTime.UtcNow;

                db.CuotasPrestamoLocal.RemoveRange(existing.Cuotas);
                existing.Cuotas = prestamo.Cuotas.Select(c => new CuotaPrestamoLocal
                {
                    Id = Guid.NewGuid(),
                    PrestamoLocalId = existing.Id,
                    NumeroCuota = c.NumeroCuota,
                    FechaVencimiento = c.FechaVencimiento,
                    MontoCuota = c.MontoCuota,
                    Capital = c.Capital,
                    Interes = c.Interes,
                    SaldoRestante = pagadasLocales.Contains(c.NumeroCuota) ? 0 : c.SaldoRestante,
                    EstadoCuotaNombre = pagadasLocales.Contains(c.NumeroCuota) ? "Pagada" : c.EstadoCuotaNombre
                }).ToList();
            }

            await db.SaveChangesAsync(ct);
        }

        public async Task<PrestamoLocal?> GetPrestamoByServerIdAsync(Guid serverPrestamoId, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.PrestamosLocal
                .Include(p => p.Cuotas)
                .FirstOrDefaultAsync(p => p.ServerPrestamoId == serverPrestamoId, ct);
        }

        public async Task<PrestamoLocal?> MarcarCuotaPagadaOfflineAsync(Guid prestamoServerId, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var prestamo = await db.PrestamosLocal
                .Include(p => p.Cuotas)
                .FirstOrDefaultAsync(p => p.ServerPrestamoId == prestamoServerId, ct);
            if (prestamo is null)
                return null;

            var cuota = prestamo.Cuotas
                .OrderBy(c => c.NumeroCuota)
                .FirstOrDefault(c => c.EstadoCuotaNombre != "Pagada");
            if (cuota is not null)
            {
                cuota.EstadoCuotaNombre = "Pagada";
                cuota.SaldoRestante = 0;
                prestamo.SaldoPendiente = Math.Max(0, prestamo.SaldoPendiente - cuota.MontoCuota);
                prestamo.SaldoCapital = Math.Max(0, prestamo.SaldoCapital - cuota.Capital);
            }

            prestamo.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return prestamo;
        }

        public async Task IniciarVisitaAsync(Guid visitaLocalId, GeoPosition? position, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var visita = await db.Visitas.FindAsync(new object[] { visitaLocalId }, ct);
            if (visita is null) throw new InvalidOperationException("Visita no encontrada");
            if (visita.EstadoAgendaNombre != "Pendiente")
                throw new InvalidOperationException("La visita ya fue iniciada");

            var pos = position ?? await _geo.GetCurrentPositionAsync(ct);

            visita.FechaInicio = DateTime.UtcNow;
            visita.LatitudInicio = pos?.Latitude;
            visita.LongitudInicio = pos?.Longitude;
            visita.EstadoAgendaNombre = "EnCurso";
            visita.UpdatedAt = DateTime.UtcNow;
            visita.IsSynced = false;

            await db.SaveChangesAsync(ct);
            await EnqueueAsync(db, "Visita", visita.Id, "Update", priority: 3);
        }

        public async Task CompletarVisitaAsync(Guid visitaLocalId, CompletarVisitaLocalData data, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var visita = await db.Visitas.FindAsync(new object[] { visitaLocalId }, ct);
            if (visita is null) throw new InvalidOperationException("Visita no encontrada");
            if (visita.EstadoAgendaNombre != "EnCurso")
                throw new InvalidOperationException("La visita no está en curso");

            var finUtc = DateTime.UtcNow;
            visita.FechaFin = finUtc;
            visita.FechaRealizada = finUtc;
            visita.LatitudFin = data.PosicionFin?.Latitude;
            visita.LongitudFin = data.PosicionFin?.Longitude;
            visita.Notas = data.Notas;
            visita.Resultado = data.Resultado;
            visita.PersonaContacto = data.PersonaContacto;
            visita.FirmaBase64 = data.FirmaBase64;
            visita.EvidenciaFotografica = data.EvidenciaFotografica;
            visita.ActividadIdsJson = data.ActividadIds.Count > 0
                ? JsonSerializer.Serialize(data.ActividadIds)
                : null;

            if (visita.FechaInicio.HasValue)
                visita.DuracionMinutos = (finUtc - visita.FechaInicio.Value).TotalMinutes;

            visita.EstadoAgendaNombre = "Realizada";
            visita.UpdatedAt = finUtc;
            visita.IsSynced = false;

            await db.SaveChangesAsync(ct);
            await EnqueueAsync(db, "Visita", visita.Id, "Update", priority: 3);
        }

        public async Task CancelarVisitaAsync(Guid visitaLocalId, string? notas, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var visita = await db.Visitas.FindAsync(new object[] { visitaLocalId }, ct);
            if (visita is null) throw new InvalidOperationException("Visita no encontrada");

            visita.EstadoAgendaNombre = "Cancelada";
            visita.Notas = notas;
            visita.UpdatedAt = DateTime.UtcNow;
            visita.IsSynced = false;

            await db.SaveChangesAsync(ct);
            await EnqueueAsync(db, "Visita", visita.Id, "Update", priority: 3);
        }

        public async Task GuardarPagoAsync(Guid visitaLocalId, PagoLocal pago, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var visita = await db.Visitas.FindAsync(new object[] { visitaLocalId }, ct);
            if (visita is null) throw new InvalidOperationException("Visita no encontrada");

            pago.VisitaLocalId = visitaLocalId;
            pago.IsSynced = false;
            pago.UpdatedAt = DateTime.UtcNow;

            db.Pagos.Add(pago);
            visita.IsSynced = false;
            visita.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);
            await EnqueueAsync(db, "Pago", pago.Id, "Create", priority: 5);
        }

        public async Task GuardarPagoSincronizadoAsync(Guid visitaLocalId, PagoDto pago, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var visita = await db.Visitas.FindAsync(new object[] { visitaLocalId }, ct);
            if (visita is null)
                throw new InvalidOperationException("Visita no encontrada");

            var pagoLocal = await db.Pagos.FirstOrDefaultAsync(p => p.ServerPagoId == pago.Id, ct);
            if (pagoLocal is null)
            {
                pagoLocal = new PagoLocal { Id = Guid.NewGuid(), ServerPagoId = pago.Id };
                db.Pagos.Add(pagoLocal);
            }

            pagoLocal.VisitaLocalId = visitaLocalId;
            pagoLocal.PrestamoId = pago.PrestamoId;
            pagoLocal.MontoPagado = pago.MontoPagado;
            pagoLocal.MonedaId = pago.MonedaId;
            pagoLocal.MonedaCodigo = pago.MonedaCodigo;
            pagoLocal.FechaPago = pago.FechaPago;
            pagoLocal.MetodoPagoId = pago.MetodoPagoId;
            pagoLocal.MetodoPagoNombre = pago.MetodoPagoNombre;
            pagoLocal.NumeroRecibo = pago.NumeroRecibo;
            pagoLocal.NumeroTransaccion = pago.NumeroTransaccion;
            pagoLocal.Banco = pago.Banco;
            pagoLocal.Notas = pago.Notas;
            pagoLocal.IsSynced = true;
            pagoLocal.SyncHash = null;
            pagoLocal.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);
        }

        public async Task<List<VisitaLocal>> GetVisitasPendientesSyncAsync(CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.Visitas
                .AsNoTracking()
                .Where(v => !v.IsSynced)
                .ToListAsync(ct);
        }

        public async Task<PagoLocal?> GetPagoByIdAsync(Guid id, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.Pagos
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id || p.ServerPagoId == id, ct);
        }

        public async Task GuardarPagoDtoAsync(PagoDto pago, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var pagoLocal = await db.Pagos.FirstOrDefaultAsync(p => p.ServerPagoId == pago.Id, ct);
            if (pagoLocal is null)
            {
                pagoLocal = new PagoLocal { Id = Guid.NewGuid(), ServerPagoId = pago.Id };
                db.Pagos.Add(pagoLocal);
            }

            pagoLocal.PrestamoId = pago.PrestamoId;
            pagoLocal.MontoPagado = pago.MontoPagado;
            pagoLocal.MonedaId = pago.MonedaId;
            pagoLocal.MonedaCodigo = pago.MonedaCodigo;
            pagoLocal.FechaPago = pago.FechaPago;
            pagoLocal.MetodoPagoId = pago.MetodoPagoId;
            pagoLocal.MetodoPagoNombre = pago.MetodoPagoNombre;
            pagoLocal.NumeroRecibo = pago.NumeroRecibo;
            pagoLocal.NumeroTransaccion = pago.NumeroTransaccion;
            pagoLocal.Banco = pago.Banco;
            pagoLocal.Notas = pago.Notas;
            pagoLocal.IsSynced = true;
            pagoLocal.SyncHash = null;
            pagoLocal.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);
        }

        /// <summary>
        /// Limpia rutas, visitas, pagos y préstamos de jornadas anteriores que ya están en el
        /// servidor, dejando intacto todo lo que tenga cambios pendientes. Garantiza que el
        /// dispositivo no acumule jornadas viejas y que el recibo de hoy sea reproducible.
        /// </summary>
        public async Task LimpiarJornadasAnterioresAsync(CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var hoy = DateOnly.FromDateTime(DateTime.Now);

            var rutasViejas = await db.Rutas
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.Pago)
                .Where(r => r.Fecha < hoy)
                .ToListAsync(ct);

            foreach (var ruta in rutasViejas)
            {
                var conPendiente = ruta.Visitas.Any(v => !v.IsSynced);
                var conPagoLocal = ruta.Visitas.Any(v => v.Pago is not null && !v.Pago!.IsSynced);
                if (conPendiente || conPagoLocal)
                    continue;

                var pagos = ruta.Visitas.Where(v => v.Pago is not null).Select(v => v.Pago).ToList();
                if (pagos.Count != 0)
                    db.Pagos.RemoveRange(pagos);

                db.Rutas.Remove(ruta);
            }

            await db.SaveChangesAsync(ct);
        }

        public async Task<List<PagoLocal>> GetPagosPendientesSyncAsync(CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.Pagos
                .AsNoTracking()
                .Where(p => !p.IsSynced)
                .ToListAsync(ct);
        }

        public async Task MarcarSincronizadoAsync<T>(T entity, CancellationToken ct = default) where T : class, ILocalEntity
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            db.Set<T>().Attach(entity);
            entity.IsSynced = true;
            entity.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }

        private static async Task EnqueueAsync(LocalDbContext db, string entityType, Guid entityId, string operation, int priority)
        {
            var existing = await db.SyncQueue
                .FirstOrDefaultAsync(q => q.EntityType == entityType && q.EntityId == entityId, CancellationToken.None);

            if (existing is not null)
            {
                existing.Operation = operation;
                existing.PayloadJson = "{}"; // se regenera en el sync service
                existing.Priority = priority;
                existing.LastAttemptAt = null;
            }
            else
            {
                db.SyncQueue.Add(new SyncQueueItem
                {
                    Id = Guid.NewGuid(),
                    EntityType = entityType,
                    EntityId = entityId,
                    Operation = operation,
                    PayloadJson = "{}",
                    Priority = priority,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await db.SaveChangesAsync(CancellationToken.None);
        }
    }
}
