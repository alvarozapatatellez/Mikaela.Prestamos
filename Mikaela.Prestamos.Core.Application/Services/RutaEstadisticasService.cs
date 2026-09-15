using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class RutaEstadisticasService : IRutaEstadisticasService
    {
        private readonly PrestamosDbContext _db;
        private readonly ICurrentUserContext _currentUser;
        private readonly IZonaHorariaService _zonaHoraria;
        private readonly IGeocercaService _geocercaService;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;
        private readonly ITenantContext _tenantContext;

        public RutaEstadisticasService(
            PrestamosDbContext db,
            ICurrentUserContext currentUser,
            IZonaHorariaService zonaHoraria,
            IGeocercaService geocercaService,
            IUserSupervisionAssignmentRepository supervisorRepo,
            ITenantContext tenantContext)
        {
            _db = db;
            _currentUser = currentUser;
            _zonaHoraria = zonaHoraria;
            _geocercaService = geocercaService;
            _supervisorRepo = supervisorRepo;
            _tenantContext = tenantContext;
        }

        public async Task<List<VisitaActivaDto>> GetVisitasActivasAsync(CancellationToken cancellationToken = default)
        {
            var scope = await ObtenerScopeAsync(cancellationToken);
            var estadoEnCurso = await _db.EstadosAgenda.FirstOrDefaultAsync(e => e.Nombre == "EnCurso", cancellationToken);
            if (estadoEnCurso is null)
                return [];

            var query = _db.AgendasGestion
                .Include(a => a.RutaVisita)
                .Include(a => a.EstadoAgenda)
                .Include(a => a.GestionCobranza)
                    .ThenInclude(g => g!.Prestamo)
                        .ThenInclude(p => p.Cliente)
                .Where(a => a.EstadoAgendaId == estadoEnCurso.Id);

            if (scope is not null)
                query = query.Where(a => scope.Contains(a.GestorId));

            var visitas = await query
                .OrderBy(a => a.GestorId)
                .ThenBy(a => a.FechaInicio)
                .ToListAsync(cancellationToken);

            var gestorNombres = await ObtenerGestorNombresAsync(visitas.Select(v => v.GestorId), cancellationToken);

            return visitas.Select(a => new VisitaActivaDto
            {
                VisitaId = a.Id,
                RutaId = a.RutaVisitaId ?? Guid.Empty,
                NombreRuta = a.RutaVisita?.Nombre ?? string.Empty,
                GestorId = a.GestorId,
                GestorNombre = gestorNombres.GetValueOrDefault(a.GestorId) ?? "Sin gestor asociado",
                ClienteId = a.GestionCobranza?.Prestamo?.ClienteId,
                ClienteNombre = a.GestionCobranza?.Prestamo?.Cliente?.NombreCompleto ?? string.Empty,
                PrestamoCodigo = a.GestionCobranza?.Prestamo?.Codigo,
                Direccion = a.GestionCobranza?.Prestamo?.Cliente?.Direccion ?? a.DireccionVisita,
                Telefono = a.GestionCobranza?.Prestamo?.Cliente?.Telefono,
                Latitud = a.UbicacionInicio.GetLatitud(),
                Longitud = a.UbicacionInicio.GetLongitud(),
                FechaProgramada = a.FechaProgramada,
                FechaInicio = a.FechaInicio,
                DuracionMinutos = a.FechaInicio.HasValue
                    ? Math.Round((DateTime.UtcNow - a.FechaInicio.Value).TotalMinutes, 1)
                    : 0,
                DentroGeocerca = a.DentroGeocerca,
                DistanciaGeocercaMts = a.DistanciaGeocercaMts,
                EstadoAgendaNombre = a.EstadoAgenda?.Nombre ?? string.Empty,
            }).ToList();
        }

        public async Task<RecorridoRutaDto?> GetRecorridoAsync(Guid rutaId, CancellationToken cancellationToken = default)
        {
            var scope = await ObtenerScopeAsync(cancellationToken);

            var ruta = await _db.RutasVisita
                .Include(r => r.EstadoRuta)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.EstadoAgenda)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.GestionCobranza)
                        .ThenInclude(g => g!.Prestamo)
                            .ThenInclude(p => p.Cliente)
                .FirstOrDefaultAsync(r => r.Id == rutaId, cancellationToken);

            if (ruta is null)
                return null;

            if (scope is not null && !scope.Contains(ruta.GestorId))
                throw new UnauthorizedAccessException("No tiene permiso para ver el recorrido de esta ruta");

            var gestorNombre = (await _db.GestoresCobranza
                .FirstOrDefaultAsync(g => g.AuthUserId == ruta.GestorId, cancellationToken))?.NombreCompleto ?? ruta.GestorId;

            return new RecorridoRutaDto
            {
                RutaId = ruta.Id,
                Nombre = ruta.Nombre ?? string.Empty,
                GestorId = ruta.GestorId,
                GestorNombre = gestorNombre,
                Fecha = ruta.Fecha,
                EstadoRutaNombre = ruta.EstadoRuta?.Nombre ?? string.Empty,
                Puntos = ruta.Visitas
                    .OrderBy(v => v.FechaInicio)
                    .Select(v => new RecorridoPuntoDto
                    {
                        VisitaId = v.Id,
                        ClienteNombre = v.GestionCobranza?.Prestamo?.Cliente?.NombreCompleto ?? string.Empty,
                        PrestamoCodigo = v.GestionCobranza?.Prestamo?.Codigo,
                        Direccion = v.GestionCobranza?.Prestamo?.Cliente?.Direccion ?? v.DireccionVisita,
                        Latitud = v.UbicacionInicio.GetLatitud() ?? v.GestionCobranza?.Prestamo?.Cliente?.Ubicacion.GetLatitud(),
                        Longitud = v.UbicacionInicio.GetLongitud() ?? v.GestionCobranza?.Prestamo?.Cliente?.Ubicacion.GetLongitud(),
                        LatitudFin = v.UbicacionFin.GetLatitud(),
                        LongitudFin = v.UbicacionFin.GetLongitud(),
                        FechaInicio = v.FechaInicio,
                        FechaFin = v.FechaFin,
                        DuracionMinutos = v.FechaInicio.HasValue && v.FechaFin.HasValue
                            ? Math.Round((v.FechaFin.Value - v.FechaInicio.Value).TotalMinutes, 1)
                            : null,
                        EstadoAgendaNombre = v.EstadoAgenda?.Nombre ?? string.Empty,
                        DentroGeocerca = v.DentroGeocerca,
                        Resultado = v.Resultado,
                    })
                    .ToList(),
            };
        }

        public async Task<RutasEstadisticasDto> GetEstadisticasAsync(CancellationToken cancellationToken = default)
        {
            var scope = await ObtenerScopeAsync(cancellationToken);
            var tenantId = _tenantContext.TenantId ?? Guid.Empty;
            var hoyInicioUtc = await _zonaHoraria.ObtenerHoyInicioUtcAsync(tenantId, cancellationToken);
            var mananaInicioUtc = (await _zonaHoraria.ObtenerHoyInicioUtcAsync(tenantId, cancellationToken)).AddDays(1);

            var estadoRutaEnCurso = await _db.EstadosRuta.FirstOrDefaultAsync(e => e.Nombre == "EnCurso", cancellationToken);
            var estadoAgendaEnCurso = await _db.EstadosAgenda.FirstOrDefaultAsync(e => e.Nombre == "EnCurso", cancellationToken);
            var estadoAgendaRealizada = await _db.EstadosAgenda.FirstOrDefaultAsync(e => e.Nombre == "Realizada", cancellationToken);

            var rutasQuery = _db.RutasVisita.AsQueryable();
            var agendasQuery = _db.AgendasGestion.AsQueryable();
            var pagosQuery = _db.Pagos.AsQueryable();

            if (scope is not null)
            {
                rutasQuery = rutasQuery.Where(r => scope.Contains(r.GestorId));
                agendasQuery = agendasQuery.Where(a => scope.Contains(a.GestorId));
                pagosQuery = pagosQuery.Where(p => p.Prestamo.GestorId != null && scope.Contains(p.Prestamo.GestorId));
            }

            var dto = new RutasEstadisticasDto
            {
                RutasEnCurso = estadoRutaEnCurso is null ? 0 : await rutasQuery.CountAsync(r => r.EstadoRutaId == estadoRutaEnCurso.Id, cancellationToken),
            };

            var visitasEnCurso = estadoAgendaEnCurso is null
                ? []
                : await agendasQuery
                    .Where(a => a.EstadoAgendaId == estadoAgendaEnCurso.Id)
                    .Select(a => new { a.Id, a.GestorId, a.FechaInicio, a.DentroGeocerca })
                    .ToListAsync(cancellationToken);

            dto.VisitasEnCurso = visitasEnCurso.Count;
            dto.FueraDeGeocerca = visitasEnCurso.Count(v => v.DentroGeocerca == false);
            dto.TotalGestoresEnCampo = visitasEnCurso.Select(v => v.GestorId).Distinct().Count();

            dto.VisitasProgramadasHoy = await agendasQuery
                .CountAsync(a => a.FechaProgramada >= hoyInicioUtc && a.FechaProgramada < mananaInicioUtc, cancellationToken);

            var completadasHoy = estadoAgendaRealizada is null
                ? []
                : await agendasQuery
                    .Where(a => a.EstadoAgendaId == estadoAgendaRealizada.Id
                        && a.FechaFin >= hoyInicioUtc && a.FechaFin < mananaInicioUtc)
                    .Select(a => new { a.FechaInicio, a.FechaFin, a.DentroGeocerca })
                    .ToListAsync(cancellationToken);

            dto.VisitasCompletadasHoy = completadasHoy.Count;

            var duraciones = completadasHoy
                .Where(c => c.FechaInicio.HasValue && c.FechaFin.HasValue)
                .Select(c => (c.FechaFin!.Value - c.FechaInicio!.Value).TotalMinutes)
                .ToList();
            dto.DuracionPromedioMinutos = duraciones.Count > 0 ? Math.Round(duraciones.Average(), 1) : null;

            var dentroGeocerca = completadasHoy.Count(c => c.DentroGeocerca == true);
            dto.PorcentajeDentroGeocerca = completadasHoy.Count > 0
                ? Math.Round(dentroGeocerca * 100.0 / completadasHoy.Count, 1)
                : 0;

            dto.CobrosRegistradosHoy = await pagosQuery
                .CountAsync(p => !p.Anulado && p.FechaPago >= hoyInicioUtc && p.FechaPago < mananaInicioUtc, cancellationToken);
            dto.MontoCobradoHoy = await pagosQuery
                .Where(p => !p.Anulado && p.FechaPago >= hoyInicioUtc && p.FechaPago < mananaInicioUtc)
                .SumAsync(p => p.MontoPagado, cancellationToken);

            var tiempoMinimo = await _geocercaService.ObtenerTiempoMinimoVisitaMinutosAsync(tenantId, cancellationToken);
            dto.AlertasProlongadasActivas = visitasEnCurso.Count(v =>
                v.FechaInicio.HasValue && (DateTime.UtcNow - v.FechaInicio.Value).TotalMinutes > tiempoMinimo);

            return dto;
        }

        public async Task<List<ClienteMapaDto>> GetClientesMapaAsync(CancellationToken cancellationToken = default)
        {
            var scope = await ObtenerScopeAsync(cancellationToken);

            var query = _db.Clientes.AsQueryable();
            if (scope is not null)
                query = query.Where(c => c.GestorId != null && scope.Contains(c.GestorId));

            var clientes = await query.ToListAsync(cancellationToken);

            var gestorLocalIds = clientes.Select(c => c.GestorId).Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id!).Distinct().ToList();
            var gestorNombres = gestorLocalIds.Count == 0
                ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                : await _db.GestoresCobranza
                    .Where(g => gestorLocalIds.Contains(g.AuthUserId))
                    .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, StringComparer.OrdinalIgnoreCase, cancellationToken);

            var estadoEnCurso = await _db.EstadosAgenda.FirstOrDefaultAsync(e => e.Nombre == "EnCurso", cancellationToken);
            var clienteIdsEnVisita = estadoEnCurso is null
                ? new HashSet<Guid>()
                : (await _db.AgendasGestion
                    .Where(a => a.EstadoAgendaId == estadoEnCurso.Id)
                    .Select(a => a.GestionCobranza!.Prestamo!.ClienteId)
                    .ToListAsync(cancellationToken)).ToHashSet();

            return clientes.Select(c => new ClienteMapaDto
            {
                ClienteId = c.Id,
                NombreCompleto = c.NombreCompleto,
                Direccion = c.Direccion,
                Telefono = c.Telefono,
                Latitud = c.Ubicacion.GetLatitud(),
                Longitud = c.Ubicacion.GetLongitud(),
                RadioGeocercaMts = c.RadioGeocercaMts,
                GestorId = c.GestorId,
                GestorNombre = c.GestorId is not null
                    ? gestorNombres.GetValueOrDefault(c.GestorId) ?? "Sin gestor asociado"
                    : "Sin gestor asociado",
                TieneVisitaActiva = clienteIdsEnVisita.Contains(c.Id),
            }).ToList();
        }

        public async Task<List<VisitaMapaDto>> GetVisitasMapaAsync(DateOnly? desde, DateOnly? hasta, string? gestorId, CancellationToken cancellationToken = default)
        {
            var scope = await ObtenerScopeAsync(cancellationToken);
            var tenantId = _tenantContext.TenantId ?? Guid.Empty;

            DateTime? desdeUtc = null;
            DateTime? hastaUtc = null;
            if (desde.HasValue)
                desdeUtc = await _zonaHoraria.ConvertirLocalAUtoAsync(desde.Value.ToDateTime(TimeOnly.MinValue), tenantId, cancellationToken);
            if (hasta.HasValue)
                hastaUtc = (await _zonaHoraria.ConvertirLocalAUtoAsync(hasta.Value.ToDateTime(TimeOnly.MinValue), tenantId, cancellationToken)).AddDays(1);

            var query = _db.AgendasGestion
                .Include(a => a.RutaVisita)
                .Include(a => a.EstadoAgenda)
                .Include(a => a.GestionCobranza)
                    .ThenInclude(g => g!.Prestamo)
                        .ThenInclude(p => p.Cliente)
                .AsQueryable();

            if (desdeUtc.HasValue)
                query = query.Where(a => a.FechaProgramada >= desdeUtc.Value);
            if (hastaUtc.HasValue)
                query = query.Where(a => a.FechaProgramada < hastaUtc.Value);
            if (!string.IsNullOrWhiteSpace(gestorId))
                query = query.Where(a => a.GestorId == gestorId);
            if (scope is not null)
                query = query.Where(a => scope.Contains(a.GestorId));

            var visitas = await query
                .OrderBy(a => a.GestorId)
                .ThenBy(a => a.FechaProgramada)
                .ToListAsync(cancellationToken);

            var gestorNombres = await ObtenerGestorNombresAsync(visitas.Select(v => v.GestorId), cancellationToken);

            return visitas.Select(a => new VisitaMapaDto
            {
                VisitaId = a.Id,
                RutaId = a.RutaVisitaId ?? Guid.Empty,
                NombreRuta = a.RutaVisita?.Nombre ?? string.Empty,
                GestorId = a.GestorId,
                GestorNombre = gestorNombres.GetValueOrDefault(a.GestorId) ?? "Sin gestor asociado",
                ClienteId = a.GestionCobranza?.Prestamo?.ClienteId,
                ClienteNombre = a.GestionCobranza?.Prestamo?.Cliente?.NombreCompleto ?? string.Empty,
                PrestamoCodigo = a.GestionCobranza?.Prestamo?.Codigo,
                Direccion = a.GestionCobranza?.Prestamo?.Cliente?.Direccion ?? a.DireccionVisita,
                Latitud = a.UbicacionInicio.GetLatitud() ?? a.GestionCobranza?.Prestamo?.Cliente?.Ubicacion.GetLatitud(),
                Longitud = a.UbicacionInicio.GetLongitud() ?? a.GestionCobranza?.Prestamo?.Cliente?.Ubicacion.GetLongitud(),
                FechaProgramada = a.FechaProgramada,
                FechaInicio = a.FechaInicio,
                FechaFin = a.FechaFin,
                DuracionMinutos = a.FechaInicio.HasValue && a.FechaFin.HasValue
                    ? Math.Round((a.FechaFin.Value - a.FechaInicio.Value).TotalMinutes, 1)
                    : null,
                EstadoAgendaNombre = a.EstadoAgenda?.Nombre ?? string.Empty,
                DentroGeocerca = a.DentroGeocerca,
                Resultado = a.Resultado,
                RadioGeocercaMts = a.GestionCobranza?.Prestamo?.Cliente?.RadioGeocercaMts,
            }).ToList();
        }

        public async Task<List<RutaDiaDto>> GetRutasPorDiaAsync(DateOnly fecha, string? gestorId, CancellationToken cancellationToken = default)
        {
            var scope = await ObtenerScopeAsync(cancellationToken);

            var query = _db.RutasVisita
                .Include(r => r.EstadoRuta)
                .Include(r => r.Visitas)
                .Where(r => r.Fecha == fecha)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(gestorId))
                query = query.Where(r => r.GestorId == gestorId);
            if (scope is not null)
                query = query.Where(r => scope.Contains(r.GestorId));

            var rutas = await query
                .OrderBy(r => r.GestorId)
                .ThenBy(r => r.Nombre)
                .ToListAsync(cancellationToken);

            var gestorNombres = await ObtenerGestorNombresAsync(rutas.Select(r => r.GestorId), cancellationToken);

            return rutas.Select(r => new RutaDiaDto
            {
                RutaId = r.Id,
                Nombre = r.Nombre ?? string.Empty,
                GestorId = r.GestorId,
                GestorNombre = gestorNombres.GetValueOrDefault(r.GestorId) ?? "Sin gestor asociado",
                Fecha = r.Fecha,
                EstadoRutaNombre = r.EstadoRuta?.Nombre ?? string.Empty,
                TotalVisitas = r.Visitas.Count,
                VisitasConUbicacion = r.Visitas.Count(v => v.UbicacionInicio is not null),
            }).ToList();
        }

        private async Task<HashSet<string>?> ObtenerScopeAsync(CancellationToken cancellationToken)
        {
            if (_currentUser.IsPlatformOwner
                || _currentUser.Permissions.Contains("Visitas.ReadAll")
                || _currentUser.Permissions.Contains("Rutas.ReadAll"))
            {
                return null;
            }

            var subordinados = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
            var scope = new HashSet<string> { _currentUser.UserId };
            foreach (var id in subordinados)
                scope.Add(id);
            return scope;
        }

        private async Task<Dictionary<string, string>> ObtenerGestorNombresAsync(IEnumerable<string> authIds, CancellationToken cancellationToken)
        {
            var ids = authIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
            if (ids.Count == 0)
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            return await _db.GestoresCobranza
                .Where(g => ids.Contains(g.AuthUserId))
                .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, StringComparer.OrdinalIgnoreCase, cancellationToken);
        }
    }
}
