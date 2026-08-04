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
        private const string TipoVisitaCobro = "Cobro";
        private const string TipoVisitaPrimera = "PrimeraVisita";

        private readonly PrestamosDbContext _context;
        private readonly IGeoService _geoService;

        public GeneradorRutasCobroService(PrestamosDbContext context, IGeoService geoService)
        {
            _context = context;
            _geoService = geoService;
        }

        public async Task<List<RutaCobroSugeridaDto>> ObtenerSugerenciasAsync(Guid tenantId, DateOnly fecha, CancellationToken cancellationToken = default)
        {
            var candidatas = await ObtenerCandidatasAsync(tenantId, fecha, cancellationToken);
            var grupos = await AgruparAsync(tenantId, fecha, candidatas, cancellationToken);
            return grupos.Select(MapToSugerida).ToList();
        }

        public async Task<List<RutaVisitaDto>> GenerarAsync(Guid tenantId, DateOnly fecha, string userId, CancellationToken cancellationToken = default)
        {
            var candidatas = await ObtenerCandidatasAsync(tenantId, fecha, cancellationToken);
            if (candidatas.Count == 0)
                throw new InvalidOperationException("No hay visitas pendientes de cobro para generar en la fecha indicada");

            var grupos = await AgruparAsync(tenantId, fecha, candidatas, cancellationToken);
            if (grupos.Count == 0)
                throw new InvalidOperationException("Ya existen rutas automáticas para esa fecha; no se generaron duplicados");

            var estadoProgramada = await ObtenerCatalogoPorNombreAsync<EstadoRuta>(tenantId, EstadoProgramada, cancellationToken);
            var estadoPendiente = await ObtenerCatalogoPorNombreAsync<EstadoAgenda>(tenantId, EstadoPendiente, cancellationToken);

            var gestores = await ObtenerGestoresAsync(tenantId, cancellationToken);
            var creadas = new List<RutaVisita>();

            foreach (var grupo in grupos)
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

                foreach (var visita in grupo.Visitas)
                {
                    if (visita.AgendaOrigenId.HasValue)
                    {
                        var agendaOrigen = await _context.AgendasGestion
                            .IgnoreQueryFilters()
                            .Include(a => a.TipoVisita)
                            .Include(a => a.EstadoAgenda)
                            .Include(a => a.GestionCobranza)
                                .ThenInclude(g => g.Prestamo)
                                    .ThenInclude(p => p.Cliente)
                            .FirstOrDefaultAsync(a => a.Id == visita.AgendaOrigenId.Value && a.TenantId == tenantId, cancellationToken)
                            ?? throw new InvalidOperationException($"Agenda de origen {visita.AgendaOrigenId} no encontrada");

                        agendaOrigen.RutaVisitaId = ruta.Id;
                        agendaOrigen.GestorId = grupo.GestorId;
                        agendaOrigen.EstadoAgendaId = estadoPendiente.Id;
                        agendaOrigen.DireccionVisita = visita.Direccion;
                        agendaOrigen.UbicacionInicio = visita.Latitud.ToPoint(visita.Longitud);
                        agendaOrigen.Notas = visita.Notas;
                        agendaOrigen.UpdatedAt = DateTime.UtcNow;
                        agendaOrigen.UpdatedBy = userId;
                        ruta.Visitas.Add(agendaOrigen);
                    }
                    else
                    {
                        ruta.Visitas.Add(new AgendaGestion
                        {
                            TenantId = tenantId,
                            GestionCobranzaId = visita.GestionCobranzaId,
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

                _context.RutasVisita.Add(ruta);
                creadas.Add(ruta);
            }

            await _context.SaveChangesAsync(cancellationToken);

            return creadas.Select(r => MapToRutaDto(r, gestores)).ToList();
        }

        public async Task<string> ObtenerHoraGeneracionAsync(Guid tenantId, CancellationToken cancellationToken = default)
        {
            var parametro = await _context.ParametrosGenerales
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == "RutaCobro.HoraGeneracion", cancellationToken);

            return parametro is not null && !string.IsNullOrWhiteSpace(parametro.Valor) ? parametro.Valor : "22:00";
        }

        /// <summary>
        /// Recolecta las visitas candidatas: cuotas Pendiente/Vencida con gestión de cobranza asignada
        /// (una visita por gestión por fecha) y agendas de "PrimeraVisita" (entrega de desembolso) pendientes sin ruta.
        /// </summary>
        private async Task<List<VisitaCandidata>> ObtenerCandidatasAsync(Guid tenantId, DateOnly fecha, CancellationToken cancellationToken)
        {
            var inicioFecha = fecha.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var finFecha = fecha.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

            var cuotas = await _context.PlanesPago
                .IgnoreQueryFilters()
                .Include(c => c.Prestamo)
                    .ThenInclude(p => p.Cliente)
                .Include(c => c.Prestamo)
                    .ThenInclude(p => p.GestionCobranza)
                .Include(c => c.EstadoCuota)
                .Where(c => c.TenantId == tenantId
                    && c.Prestamo.GestionCobranza != null
                    && c.Prestamo.GestionCobranza.GestorId != string.Empty
                    && (c.EstadoCuota.Nombre == "Pendiente" || c.EstadoCuota.Nombre == "Vencida")
                    && (c.FechaVencimiento >= inicioFecha && c.FechaVencimiento <= finFecha
                        || (c.EstadoCuota.Nombre == "Vencida" && c.FechaVencimiento < inicioFecha)))
                .ToListAsync(cancellationToken);

            var tipoVisitaCobroId = await ObtenerTipoVisitaIdAsync(tenantId, TipoVisitaCobro, cancellationToken);
            var candidatas = new List<VisitaCandidata>();

            foreach (var grupo in cuotas.GroupBy(c => c.Prestamo.GestionCobranza!.Id))
            {
                var cuotasVisita = grupo.OrderBy(c => c.NumeroCuota).ToList();
                var primera = cuotasVisita[0];
                var gestion = primera.Prestamo.GestionCobranza!;
                var cliente = primera.Prestamo.Cliente;

                candidatas.Add(new VisitaCandidata(
                    gestion.Id,
                    gestion.GestorId ?? string.Empty,
                    cliente.NombreCompleto,
                    primera.Prestamo.Codigo,
                    primera.NumeroCuota,
                    primera.FechaVencimiento,
                    tipoVisitaCobroId,
                    TipoVisitaCobro,
                    cliente.Direccion,
                    cliente.Ubicacion?.Y,
                    cliente.Ubicacion?.X,
                    cuotasVisita.Sum(c => c.MontoCuota),
                    $"Cuota(s) {string.Join(", ", cuotasVisita.Select(c => c.NumeroCuota))} - {primera.Prestamo.Codigo}"));
            }

            var agendasPrimera = await _context.AgendasGestion
                .IgnoreQueryFilters()
                .Include(a => a.TipoVisita)
                .Include(a => a.EstadoAgenda)
                .Include(a => a.GestionCobranza)
                    .ThenInclude(g => g.Prestamo)
                        .ThenInclude(p => p.Cliente)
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
                    agenda.GestionCobranzaId,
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
                    agenda.Id));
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

            var gestoresConRutaExistente = rutasExistentes.Select(r => r.GestorId).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var visitasCubiertas = rutasExistentes
                .SelectMany(r => r.Visitas)
                .Select(v => (v.GestionCobranzaId, v.TipoVisitaId))
                .ToHashSet();

            return candidatas
                .Where(c => !gestoresConRutaExistente.Contains(c.GestorId))
                .Where(c => !visitasCubiertas.Contains((c.GestionCobranzaId, c.TipoVisitaId)))
                .GroupBy(c => c.GestorId, StringComparer.OrdinalIgnoreCase)
                .Select(grupo => new GrupoRuta(
                    grupo.Key,
                    gestores.TryGetValue(grupo.Key, out var nombre) ? nombre : grupo.Key,
                    fecha,
                    OrdenarPorVecinoMasCercano(DeduplicarVisitas(grupo.ToList()))))
                .ToList();
        }

        private static List<VisitaCandidata> DeduplicarVisitas(List<VisitaCandidata> visitas)
        {
            return visitas
                .GroupBy(v => v.GestionCobranzaId)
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
                    ClienteNombre = v.ClienteNombre,
                    PrestamoCodigo = v.PrestamoCodigo,
                    NumeroCuota = v.NumeroCuota,
                    FechaProgramada = v.FechaProgramada,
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

        private async Task<Dictionary<string, string>> ObtenerGestoresAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            return await _context.GestoresCobranza
                .IgnoreQueryFilters()
                .Where(g => g.TenantId == tenantId)
                .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, cancellationToken);
        }

        private async Task<T> ObtenerCatalogoPorNombreAsync<T>(Guid tenantId, string nombre, CancellationToken cancellationToken) where T : CatalogoBase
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

        private static RutaVisitaDto MapToRutaDto(RutaVisita r, Dictionary<string, string> gestores)
        {
            return new RutaVisitaDto
            {
                Id = r.Id,
                GestorId = r.GestorId,
                GestorNombre = gestores.TryGetValue(r.GestorId, out var nombre) ? nombre : r.GestorId,
                Nombre = r.Nombre,
                Fecha = r.Fecha,
                EstadoRutaId = r.EstadoRutaId,
                EstadoRutaNombre = r.EstadoRuta?.Nombre ?? string.Empty,
                EsRutaCobroAutomatica = r.EsRutaCobroAutomatica,
                CreatedAt = r.CreatedAt,
                Visitas = r.Visitas.Select(a => new AgendaGestionDto
                {
                    Id = a.Id,
                    GestionCobranzaId = a.GestionCobranzaId,
                    RutaVisitaId = a.RutaVisitaId,
                    GestorId = a.GestorId,
                    FechaProgramada = a.FechaProgramada,
                    TipoVisitaId = a.TipoVisitaId,
                    TipoVisitaNombre = a.TipoVisita?.Nombre ?? string.Empty,
                    EstadoAgendaId = a.EstadoAgendaId,
                    EstadoAgendaNombre = a.EstadoAgenda?.Nombre ?? string.Empty,
                    DireccionVisita = a.DireccionVisita,
                    Notas = a.Notas,
                    ClienteNombre = a.GestionCobranza?.Prestamo?.Cliente?.NombreCompleto,
                }).ToList(),
            };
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
            Guid? AgendaOrigenId = null);

        private sealed record GrupoRuta(string GestorId, string GestorNombre, DateOnly Fecha, List<VisitaCandidata> Visitas);
    }
}
