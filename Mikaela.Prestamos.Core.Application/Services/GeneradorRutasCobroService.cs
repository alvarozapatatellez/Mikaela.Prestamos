using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class GeneradorRutasCobroService : IGeneradorRutasCobroService
    {
        private const string EstadoProgramada = "Programada";
        private const string EstadoPendiente = "Pendiente";
        private const string EstadoEnCurso = "EnCurso";
        private const string EstadoRealizada = "Realizada";
        private const string EstadoCompletada = "Completada";
        private const string EstadoCancelada = "Cancelada";
        private const string EstadoEnMora = "EnMora";
        private const string TipoVisitaCobro = "Cobro";
        private const string TipoVisitaPrimera = "PrimeraVisita";

        private readonly PrestamosDbContext _context;
        private readonly IGeoService _geoService;
        private readonly IZonaHorariaService _zonaHoraria;

        public GeneradorRutasCobroService(PrestamosDbContext context, IGeoService geoService, IZonaHorariaService zonaHoraria)
        {
            _context = context;
            _geoService = geoService;
            _zonaHoraria = zonaHoraria;
        }

        /// <summary>Días que la empresa no cobra (Cartera.DiasNoCobro, 0=Domingo..6=Sábado, acepta 7 como domingo). Vacío = se cobra todos los días.</summary>
        private async Task<List<int>> LeerDiasNoCobroAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            var parametro = await _context.ParametrosGenerales
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == "Cartera.DiasNoCobro", cancellationToken);
            return AmortizacionHelper.LeerDiasNoCobro(parametro?.Valor);
        }

        public async Task<List<RutaCobroSugeridaDto>> ObtenerSugerenciasAsync(Guid tenantId, DateOnly fecha, CancellationToken cancellationToken = default)        {
            var candidatas = await ObtenerCandidatasAsync(tenantId, fecha, cancellationToken);
            var grupos = await AgruparAsync(tenantId, fecha, candidatas, cancellationToken);
            return grupos.Select(MapToSugerida).ToList();
        }

        public async Task<List<RutaVisitaDto>> GenerarAsync(Guid tenantId, DateOnly fecha, string userId, CancellationToken cancellationToken = default)
        {
            // Días en que la empresa no cobra (Cartera.DiasNoCobro): ese día no se genera
            // ninguna ruta, ni siquiera para cuotas atrasadas. El gestor sigue pudiendo
            // registrar un pago a mano desde la app; simplemente no hay ruta programada.
            var diasNoCobro = await LeerDiasNoCobroAsync(tenantId, cancellationToken);
            if (diasNoCobro.Contains((int)fecha.DayOfWeek))
            {
                return new List<RutaVisitaDto>();
            }

            await CrearGestionesFaltantesAsync(tenantId, fecha, userId, cancellationToken);

            var candidatas = await ObtenerCandidatasAsync(tenantId, fecha, cancellationToken);
            if (candidatas.Count == 0)
                throw new InvalidOperationException("No hay visitas pendientes de cobro para generar en la fecha indicada");

            var grupos = await AgruparAsync(tenantId, fecha, candidatas, cancellationToken);
            if (grupos.Count == 0)
                throw new InvalidOperationException("Todas las visitas pendientes ya están cubiertas en rutas existentes para esa fecha");

            var estadoProgramada = await ObtenerCatalogoPorNombreAsync<EstadoRuta>(tenantId, EstadoProgramada, cancellationToken);
            var estadoPendiente = await ObtenerCatalogoPorNombreAsync<EstadoAgenda>(tenantId, EstadoPendiente, cancellationToken);

            var gestores = await ObtenerGestoresAsync(tenantId, cancellationToken);
            var creadas = new List<RutaVisita>();
            var rutasAfectadasIds = new List<Guid>();

            foreach (var grupo in grupos)
            {
                Guid rutaId;
                if (grupo.RutaExistenteId.HasValue)
                {
                    rutaId = grupo.RutaExistenteId.Value;
                    rutasAfectadasIds.Add(rutaId);
                }
                else
                {
                    var ruta = new RutaVisita
                    {
                        TenantId = tenantId,
                        GestorId = grupo.GestorId,
                        Nombre = $"Cobro {grupo.Fecha:yyyy-MM-dd} - {grupo.GestorNombre}",
                        Fecha = grupo.Fecha,
                        EstadoRutaId = estadoProgramada.Id,
                        EsRutaCobroAutomatica = true,
                        CreatedBy = userId,
                    };
                    _context.RutasVisita.Add(ruta);
                    creadas.Add(ruta);
                    rutaId = ruta.Id;
                    rutasAfectadasIds.Add(rutaId);
                }

                foreach (var visita in grupo.Visitas)
                {
                    if (visita.AgendaOrigenId.HasValue)
                    {
                        var agendaOrigen = await _context.AgendasGestion
                            .IgnoreQueryFilters()
                            .Include(a => a.TipoVisita)
                            .Include(a => a.EstadoAgenda)
                            .Include(a => a.GestionCobranza)
                                .ThenInclude(g => g!.Prestamo)
                                    .ThenInclude(p => p!.Cliente)
                            .FirstOrDefaultAsync(a => a.Id == visita.AgendaOrigenId.Value && a.TenantId == tenantId, cancellationToken)
                            ?? throw new InvalidOperationException($"Agenda de origen {visita.AgendaOrigenId} no encontrada");

                        agendaOrigen.RutaVisitaId = rutaId;
                        agendaOrigen.GestorId = grupo.GestorId;
                        agendaOrigen.EstadoAgendaId = estadoPendiente.Id;
                        agendaOrigen.DireccionVisita = visita.Direccion;
                        agendaOrigen.UbicacionInicio = visita.Latitud.ToPoint(visita.Longitud);
                        agendaOrigen.Notas = visita.Notas;
                        agendaOrigen.UpdatedAt = DateTime.UtcNow;
                        agendaOrigen.UpdatedBy = userId;
                    }
                    else
                    {
                        _context.AgendasGestion.Add(new AgendaGestion
                        {
                            TenantId = tenantId,
                            RutaVisitaId = rutaId,
                            GestionCobranzaId = visita.GestionClienteId.HasValue ? null : visita.GestionCobranzaId,
                            GestionClienteId = visita.GestionClienteId,
                            GestorId = grupo.GestorId,
                            FechaProgramada = visita.FechaProgramada,
                            DireccionVisita = visita.Direccion,
                            TipoVisitaId = visita.TipoVisitaId,
                            EstadoAgendaId = estadoPendiente.Id,
                            UbicacionInicio = visita.Latitud.ToPoint(visita.Longitud),
                            Notas = visita.Notas,
                            CreatedBy = userId,
                        });
                    }
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            var resultado = new List<RutaVisitaDto>();
            var ids = rutasAfectadasIds.Distinct().ToList();

            var rutasCargadas = new List<RutaVisita>(ids.Count);
            foreach (var id in ids)
            {
                var ruta = await _context.RutasVisita
                    .IgnoreQueryFilters()
                    .Include(r => r.EstadoRuta)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.TipoVisita)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.EstadoAgenda)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCobranza)
                            .ThenInclude(g => g!.Estado)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCobranza)
                            .ThenInclude(g => g!.Prestamo)
                                .ThenInclude(p => p!.Cliente)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCliente)
                            .ThenInclude(g => g!.Cliente)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCliente)
                            .ThenInclude(g => g!.Prestamo)
                                .ThenInclude(p => p!.GestionCobranza)
                                    .ThenInclude(gc => gc!.Estado)
                    .FirstAsync(r => r.Id == id, cancellationToken);
                rutasCargadas.Add(ruta);
            }

            var fechasVencimiento = await ObtenerFechasVencimientoAsync(rutasCargadas, cancellationToken);
            foreach (var ruta in rutasCargadas)
                resultado.Add(MapToRutaDto(ruta, gestores, fechasVencimiento));

            return resultado;
        }

        public async Task<string> ObtenerHoraGeneracionAsync(Guid tenantId, CancellationToken cancellationToken = default)
        {
            var parametro = await _context.ParametrosGenerales
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == "RutaCobro.HoraGeneracion", cancellationToken);

            return parametro is not null && !string.IsNullOrWhiteSpace(parametro.Valor) ? parametro.Valor : "22:00";
        }

        /// <summary>
        /// Cierra rutas de cobro automáticas de días anteriores que quedaron abiertas ("Programada"/"EnCurso").
        /// Si la ruta tiene al menos una visita realizada, se marca "Completada" (las visitas en curso pasan a
        /// "Realizada"); si no se realizó ninguna actividad, se marca "Cancelada". Los cobros no pagados se
        /// vuelven a incluir automáticamente al generar la ruta del día siguiente.
        /// </summary>
        public async Task<int> CerrarRutasVencidasAsync(Guid tenantId, DateOnly fecha, string userId, CancellationToken cancellationToken = default)
        {
            var abiertas = await _context.RutasVisita
                .IgnoreQueryFilters()
                .Include(r => r.EstadoRuta)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.EstadoAgenda)
                .Where(r => r.TenantId == tenantId
                    && r.EsRutaCobroAutomatica
                    && r.Fecha < fecha
                    && (r.EstadoRuta.Nombre == EstadoProgramada || r.EstadoRuta.Nombre == EstadoEnCurso))
                .ToListAsync(cancellationToken);

            if (abiertas.Count == 0) return 0;

            var estadoCompletada = await ObtenerCatalogoPorNombreAsync<EstadoRuta>(tenantId, EstadoCompletada, cancellationToken);
            var estadoCancelada = await ObtenerCatalogoPorNombreAsync<EstadoRuta>(tenantId, EstadoCancelada, cancellationToken);
            var estadoRealizada = await ObtenerCatalogoPorNombreAsync<EstadoAgenda>(tenantId, EstadoRealizada, cancellationToken);

            var contador = 0;
            var ahora = DateTime.UtcNow;

            foreach (var ruta in abiertas)
            {
                var tieneVisitasRealizadas = ruta.Visitas.Any(v => v.EstadoAgenda.Nombre == EstadoRealizada);

                if (tieneVisitasRealizadas)
                {
                    ruta.EstadoRutaId = estadoCompletada.Id;
                    foreach (var visita in ruta.Visitas.Where(v => v.EstadoAgenda.Nombre == EstadoEnCurso))
                    {
                        visita.EstadoAgendaId = estadoRealizada.Id;
                        visita.FechaFin = ahora;
                        visita.UpdatedAt = ahora;
                    }
                }
                else
                {
                    ruta.EstadoRutaId = estadoCancelada.Id;
                }

                ruta.UpdatedAt = ahora;
                ruta.UpdatedBy = userId;
                contador++;
            }

            await _context.SaveChangesAsync(cancellationToken);
            return contador;
        }

        /// <summary>
        /// Recolecta las visitas candidatas: cuotas Pendiente/Vencida con vencimiento menor o igual a la fecha
        /// objetivo (todo lo atrasado) con gestión de cobranza asignada, más agendas de "PrimeraVisita"
        /// (entrega de desembolso) pendientes sin ruta y gestiones de cliente programadas.
        /// </summary>
        private async Task<List<VisitaCandidata>> ObtenerCandidatasAsync(Guid tenantId, DateOnly fecha, CancellationToken cancellationToken)
        {
            var tz = await _zonaHoraria.ObtenerZonaHorariaAsync(tenantId, cancellationToken);
            var inicioFecha = TimeZoneInfo.ConvertTimeToUtc(fecha.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), tz);
            var finFecha = TimeZoneInfo.ConvertTimeToUtc(fecha.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Unspecified), tz);
            var cuotas = await ObtenerCuotasAtrasadasAsync(tenantId, fecha, cancellationToken);

            var tipoVisitaCobroId = await ObtenerTipoVisitaIdAsync(tenantId, TipoVisitaCobro, cancellationToken);
            var candidatas = new List<VisitaCandidata>();

            foreach (var grupo in cuotas.GroupBy(c => c.PrestamoId))
            {
                var cuotasVisita = grupo.OrderBy(c => c.NumeroCuota).ToList();
                var primera = cuotasVisita[0];
                var prestamo = primera.Prestamo;
                var gestion = prestamo.GestionCobranza;
                var cliente = prestamo.Cliente;
                var gestorId = !string.IsNullOrEmpty(gestion?.GestorId) ? gestion.GestorId : prestamo.GestorId ?? string.Empty;

                candidatas.Add(new VisitaCandidata(
                    gestion?.Id ?? Guid.Empty,
                    gestorId,
                    cliente.NombreCompleto,
                    prestamo.Codigo,
                    primera.NumeroCuota,
                    // La visita se programa con la fecha de la ruta (día en que se genera el cobro),
                    // no con el vencimiento de la cuota: así los clientes diarios salen a diario y los
                    // no visitados se reprograman cada día (avanzando la fecha) hasta que se les visita.
                    inicioFecha,
                    tipoVisitaCobroId,
                    TipoVisitaCobro,
                    cliente.Direccion,
                    cliente.Ubicacion?.Y,
                    cliente.Ubicacion?.X,
                    cuotasVisita.Sum(c => c.MontoCuota),
                    $"Cuota(s) {string.Join(", ", cuotasVisita.Select(c => c.NumeroCuota))} - {prestamo.Codigo}",
                    PrestamoId: prestamo.Id,
                    FechaVencimiento: primera.FechaVencimiento));
            }

            var agendasPrimera = await _context.AgendasGestion
                .IgnoreQueryFilters()
                .Include(a => a.TipoVisita)
                .Include(a => a.EstadoAgenda)
                .Include(a => a.GestionCobranza)
                    .ThenInclude(g => g!.Prestamo)
                        .ThenInclude(p => p!.Cliente)
                .Where(a => a.TenantId == tenantId
                    && a.RutaVisitaId == null
                    && a.TipoVisita.Nombre == TipoVisitaPrimera
                    && a.EstadoAgenda.Nombre == EstadoPendiente
                    && a.FechaProgramada <= finFecha
                    && !string.IsNullOrEmpty(a.GestorId))
                .ToListAsync(cancellationToken);

            foreach (var agenda in agendasPrimera)
            {
                var cliente = agenda.GestionCobranza?.Prestamo?.Cliente;
                candidatas.Add(new VisitaCandidata(
                    agenda.GestionCobranzaId ?? Guid.Empty,
                    agenda.GestorId,
                    cliente?.NombreCompleto ?? string.Empty,
                    agenda.GestionCobranza?.Prestamo?.Codigo ?? string.Empty,
                    0,
                    agenda.FechaProgramada,
                    agenda.TipoVisitaId,
                    agenda.TipoVisita.Nombre,
                    agenda.DireccionVisita,
                    cliente?.Ubicacion?.Y,
                    cliente?.Ubicacion?.X,
                    0,
                    agenda.Notas,
                    agenda.Id,
                    PrestamoId: agenda.GestionCobranza?.PrestamoId));
            }

            var gestionesCliente = await _context.GestionesCliente
                .IgnoreQueryFilters()
                .Include(g => g!.Cliente)
                .Include(g => g!.Prestamo)
                .Include(g => g.TipoGestion)
                .Include(g => g!.Estado)
                .Where(g => g.TenantId == tenantId
                    && (g.Estado.Nombre == "Pendiente" || g.Estado.Nombre == "EnCurso")
                    && g.FechaProgramada <= finFecha
                    && !string.IsNullOrEmpty(g.GestorId))
                .OrderBy(g => g.FechaProgramada)
                .ThenByDescending(g => g.Prioridad)
                .ToListAsync(cancellationToken);

            foreach (var gestion in gestionesCliente)
            {
                var tipo = gestion.TipoGestion;
                if (tipo.ActivaDesde.HasValue && gestion.FechaProgramada < tipo.ActivaDesde.Value)
                    continue;
                if (tipo.ActivaHasta.HasValue && gestion.FechaProgramada > tipo.ActivaHasta.Value)
                    continue;

                var cliente = gestion.Cliente;
                var tipoVisitaNombre = tipo.Nombre == "Desembolso" ? TipoVisitaPrimera : "Seguimiento";
                var tipoVisitaId = await ObtenerTipoVisitaIdAsync(tenantId, tipoVisitaNombre, cancellationToken);

                candidatas.Add(new VisitaCandidata(
                    Guid.Empty,
                    gestion.GestorId,
                    cliente.NombreCompleto,
                    gestion.Prestamo?.Codigo ?? string.Empty,
                    0,
                    gestion.FechaProgramada,
                    tipoVisitaId,
                    tipoVisitaNombre,
                    gestion.Direccion ?? cliente.Direccion,
                    gestion.Ubicacion?.Y ?? cliente.Ubicacion?.Y,
                    gestion.Ubicacion?.X ?? cliente.Ubicacion?.X,
                    0,
                    gestion.Notas,
                    GestionClienteId: gestion.Id,
                    PrestamoId: gestion.PrestamoId));
            }

            return candidatas;
        }

        private async Task<List<GrupoRuta>> AgruparAsync(Guid tenantId, DateOnly fecha, List<VisitaCandidata> candidatas, CancellationToken cancellationToken)
        {
            var gestores = await ObtenerGestoresAsync(tenantId, cancellationToken);

            var rutasExistentes = await _context.RutasVisita
                .IgnoreQueryFilters()
                .Include(r => r.EstadoRuta)
                .Include(r => r.Visitas)
                .Where(r => r.TenantId == tenantId
                    && r.EsRutaCobroAutomatica
                    && r.Fecha == fecha
                    && r.EstadoRuta.Nombre != "Cancelada")
                .ToListAsync(cancellationToken);

            var visitasCubiertas = rutasExistentes
                .SelectMany(r => r.Visitas)
                .Select(v => (GestionCobranzaId: v.GestionCobranzaId, GestionClienteId: v.GestionClienteId, v.TipoVisitaId))
                .ToHashSet();

            var rutasPorGestor = rutasExistentes
                .Where(r => !string.IsNullOrEmpty(r.GestorId))
                .GroupBy(r => r.GestorId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => (Guid?)g.First().Id);

            return candidatas
                .Where(c => !string.IsNullOrEmpty(c.GestorId))
                .Where(c => !visitasCubiertas.Contains((
                    c.GestionCobranzaId == Guid.Empty ? null : c.GestionCobranzaId,
                    c.GestionClienteId,
                    c.TipoVisitaId)))
                .GroupBy(c => c.GestorId, StringComparer.OrdinalIgnoreCase)
                .Select(grupo => new GrupoRuta(
                    grupo.Key,
                    gestores.TryGetValue(grupo.Key, out var nombre) ? nombre : grupo.Key,
                    fecha,
                    OrdenarPorVecinoMasCercano(DeduplicarVisitas(grupo.ToList())),
                    rutasPorGestor.GetValueOrDefault(grupo.Key)))
                .ToList();
        }

        private static List<VisitaCandidata> DeduplicarVisitas(List<VisitaCandidata> visitas)
        {
            return visitas
                .GroupBy(v => v.GestionClienteId ?? (v.GestionCobranzaId == Guid.Empty ? null : v.GestionCobranzaId))
                .Select(grupo =>
                {
                    var origen = grupo.FirstOrDefault(v => v.AgendaOrigenId.HasValue);
                    return origen ?? grupo.First();
                })
                .ToList();
        }

        private static RutaCobroSugeridaDto MapToSugerida(GrupoRuta grupo)
        {
            return new RutaCobroSugeridaDto
            {
                GestorId = grupo.GestorId,
                GestorNombre = grupo.GestorNombre,
                Fecha = grupo.Fecha,
                Visitas = grupo.Visitas.Select(v => new VisitaCobroSugeridaDto
                {
                    GestionCobranzaId = v.GestionCobranzaId,
                    GestionClienteId = v.GestionClienteId,
                    ClienteNombre = v.ClienteNombre,
                    PrestamoCodigo = v.PrestamoCodigo,
                    NumeroCuota = v.NumeroCuota,
                    FechaProgramada = v.FechaProgramada,
                    FechaVencimiento = v.FechaVencimiento,
                    TipoVisitaNombre = v.TipoVisitaNombre,
                    Direccion = v.Direccion,
                    Latitud = v.Latitud,
                    Longitud = v.Longitud,
                    MontoCuota = v.MontoCuota,
                }).ToList(),
            };
        }

        private List<VisitaCandidata> OrdenarPorVecinoMasCercano(List<VisitaCandidata> visitas)
        {
            if (visitas.Count <= 1) return visitas;

            var restantes = visitas.ToList();
            var orden = new List<VisitaCandidata>();
            var actual = restantes[0];
            restantes.RemoveAt(0);
            orden.Add(actual);

            while (restantes.Count > 0)
            {
                double? ultimaLat = actual.Latitud;
                double? ultimaLng = actual.Longitud;

                var mejorIdx = -1;
                var mejorDistancia = double.MaxValue;

                for (int i = 0; i < restantes.Count; i++)
                {
                    var candidata = restantes[i];
                    if (!candidata.Latitud.HasValue || !candidata.Longitud.HasValue)
                        continue;

                    if (!ultimaLat.HasValue || !ultimaLng.HasValue)
                    {
                        mejorIdx = i;
                        break;
                    }

                    var distancia = _geoService.CalcularDistancia(ultimaLat.Value, ultimaLng.Value, candidata.Latitud.Value, candidata.Longitud.Value);
                    if (distancia < mejorDistancia)
                    {
                        mejorDistancia = distancia;
                        mejorIdx = i;
                    }
                }

                if (mejorIdx < 0) mejorIdx = 0;
                actual = restantes[mejorIdx];
                restantes.RemoveAt(mejorIdx);
                orden.Add(actual);
            }

            return orden;
        }

        private async Task<List<PlanPago>> ObtenerCuotasAtrasadasAsync(Guid tenantId, DateOnly fecha, CancellationToken cancellationToken)
        {
            var tz = await _zonaHoraria.ObtenerZonaHorariaAsync(tenantId, cancellationToken);
            var finFecha = TimeZoneInfo.ConvertTimeToUtc(fecha.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Unspecified), tz);
            var estadosPrestamoTerminales = new[] { "Pagado", "Cancelado", "Castigado", "Refinanciado" };

            return await _context.PlanesPago
                .IgnoreQueryFilters()
                .Include(c => c.Prestamo)
                    .ThenInclude(p => p!.Cliente)
                .Include(c => c.Prestamo)
                    .ThenInclude(p => p!.GestionCobranza)
                        .ThenInclude(gc => gc!.Estado)
                .Include(c => c.Prestamo)
                    .ThenInclude(p => p.Estado)
                .Include(c => c.EstadoCuota)
                .Where(c => c.TenantId == tenantId
                    && (c.EstadoCuota.Nombre == "Pendiente" || c.EstadoCuota.Nombre == "Vencida")
                    && c.FechaVencimiento <= finFecha
                    && !estadosPrestamoTerminales.Contains(c.Prestamo.Estado.Nombre)
                    && (c.Prestamo.GestionCobranza == null
                        || c.Prestamo.GestionCobranza.Estado == null
                        || c.Prestamo.GestionCobranza.Estado.Nombre != "PendienteDesembolso")
                    // Clientes inactivos: solo se incluyen si el préstamo aún tiene saldo
                    // (candidato a recuperar cartera). Inactivo sin saldo no genera ruta.
                    && (c.Prestamo.Cliente == null
                        || c.Prestamo.Cliente.IsActive
                        || c.Prestamo.SaldoPendiente > 0))
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Crea la GestionCobranza (estado EnMora) para préstamos con cuotas atrasadas que no tienen gestión.
        /// Usa el gestor del préstamo si existe; si no, queda registrada sin gestor (sin ruta hasta asignarla).
        /// </summary>
        private async Task CrearGestionesFaltantesAsync(Guid tenantId, DateOnly fecha, string userId, CancellationToken cancellationToken)
        {
            var cuotas = await ObtenerCuotasAtrasadasAsync(tenantId, fecha, cancellationToken);
            var prestamosSinGestion = cuotas
                .Select(c => c.Prestamo)
                .Where(p => p!.GestionCobranza == null)
                .DistinctBy(p => p.Id)
                .ToList();

            if (prestamosSinGestion.Count == 0) return;

            var estadoEnMora = await ObtenerCatalogoPorNombreAsync<EstadoGestionCobranza>(tenantId, EstadoEnMora, cancellationToken);
            var gestores = await ObtenerGestoresAsync(tenantId, cancellationToken);

            foreach (var prestamo in prestamosSinGestion)
            {
                var gestorId = prestamo.GestorId ?? string.Empty;
                if (string.IsNullOrEmpty(gestorId)) continue;

                _context.GestionesCobranza.Add(new GestionCobranza
                {
                    TenantId = tenantId,
                    PrestamoId = prestamo.Id,
                    GestorId = gestorId,
                    GestorNombre = gestores.TryGetValue(gestorId, out var nombre) ? nombre : null,
                    EstadoId = estadoEnMora.Id,
                    FechaAsignacion = DateTime.UtcNow,
                    CreatedBy = userId,
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        private async Task<Dictionary<string, string>> ObtenerGestoresAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            return await _context.GestoresCobranza
                .IgnoreQueryFilters()
                .Where(g => g.TenantId == tenantId)
                .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, cancellationToken);
        }        private async Task<T> ObtenerCatalogoPorNombreAsync<T>(Guid tenantId, string nombre, CancellationToken cancellationToken) where T : CatalogoBase
        {
            return await _context.Set<T>()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Nombre == nombre, cancellationToken)
                ?? throw new InvalidOperationException($"Catálogo '{typeof(T).Name}' con nombre '{nombre}' no encontrado");
        }

        private async Task<Guid> ObtenerTipoVisitaIdAsync(Guid tenantId, string nombre, CancellationToken cancellationToken)
        {
            var tipo = await _context.TiposVisita
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == tenantId && t.Nombre == nombre, cancellationToken);
            return tipo?.Id ?? Guid.Empty;
        }

        private static RutaVisitaDto MapToRutaDto(RutaVisita r, Dictionary<string, string> gestores, IReadOnlyDictionary<Guid, DateTime>? fechasVencimiento = null)
        {
            return new RutaVisitaDto
            {
                Id = r.Id,
                GestorId = r.GestorId,
                GestorNombre = gestores.TryGetValue(r.GestorId, out var nombre) ? nombre : "Sin gestor asociado",
                Nombre = r.Nombre,
                Fecha = r.Fecha,
                EstadoRutaId = r.EstadoRutaId,
                EstadoRutaNombre = r.EstadoRuta?.Nombre ?? string.Empty,
                EsRutaCobroAutomatica = r.EsRutaCobroAutomatica,
                CreatedAt = r.CreatedAt,
                Visitas = r.Visitas.Select(a =>
                {
                    var prestamoId = a.GestionCobranza?.PrestamoId ?? a.GestionCliente?.PrestamoId;
                    return new AgendaGestionDto
                    {
                        Id = a.Id,
                        GestionCobranzaId = a.GestionCobranzaId,
                        GestionClienteId = a.GestionClienteId,
                        RutaVisitaId = a.RutaVisitaId,
                        GestorId = a.GestorId,
                        FechaProgramada = a.FechaProgramada,
                        FechaVencimiento = prestamoId.HasValue && fechasVencimiento is not null && fechasVencimiento.TryGetValue(prestamoId.Value, out var fechaVencida) ? fechaVencida : null,
                        TipoVisitaId = a.TipoVisitaId,
                        TipoVisitaNombre = a.TipoVisita?.Nombre ?? string.Empty,
                        EstadoAgendaId = a.EstadoAgendaId,
                        EstadoAgendaNombre = a.EstadoAgenda?.Nombre ?? string.Empty,
                        DireccionVisita = a.DireccionVisita,
                        Notas = a.Notas,
                        ClienteNombre = a.GestionCobranza?.Prestamo?.Cliente?.NombreCompleto
                            ?? a.GestionCliente?.Cliente?.NombreCompleto,
                        ClienteActivo = a.GestionCobranza?.Prestamo?.Cliente?.IsActive
                            ?? a.GestionCliente?.Cliente?.IsActive,
                    };
                }).ToList(),
            };
        }

        private async Task<Dictionary<Guid, DateTime>> ObtenerFechasVencimientoAsync(List<RutaVisita> rutas, CancellationToken cancellationToken)
        {
            var ids = rutas
                .SelectMany(r => r.Visitas)
                .Select(v => v.GestionCobranza?.PrestamoId ?? v.GestionCliente?.PrestamoId)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToList();

            if (ids.Count == 0)
                return new Dictionary<Guid, DateTime>();

            return await _context.PlanesPago
                .Where(p => ids.Contains(p.PrestamoId) && p.EstadoCuota.Nombre != "Pagada")
                .GroupBy(p => p.PrestamoId)
                .Select(g => new { PrestamoId = g.Key, Fecha = g.Min(p => p.FechaVencimiento) })
                .ToDictionaryAsync(x => x.PrestamoId, x => x.Fecha, cancellationToken);
        }

        private sealed record VisitaCandidata(
            Guid GestionCobranzaId,
            string GestorId,
            string ClienteNombre,
            string PrestamoCodigo,
            int NumeroCuota,
            DateTime FechaProgramada,
            Guid TipoVisitaId,
            string TipoVisitaNombre,
            string? Direccion,
            double? Latitud,
            double? Longitud,
            decimal MontoCuota,
            string? Notas,
            Guid? AgendaOrigenId = null,
            Guid? GestionClienteId = null,
            Guid? PrestamoId = null,
            DateTime? FechaVencimiento = null);

        private sealed record GrupoRuta(string GestorId, string GestorNombre, DateOnly Fecha, List<VisitaCandidata> Visitas, Guid? RutaExistenteId = null);
    }
}
