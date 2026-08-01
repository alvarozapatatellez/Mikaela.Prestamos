using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using NetTopologySuite.Geometries;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class GeocercaService : IGeocercaService
    {
        private const double MetrosPorKm = 1000.0;

        private readonly IGeoService _geoService;
        private readonly PrestamosDbContext _context;

        public GeocercaService(IGeoService geoService, PrestamosDbContext context)
        {
            _geoService = geoService;
            _context = context;
        }

        public async Task<GeocercaResult> ValidarAsync(Guid tenantId, Point? clienteUbicacion, double? latitud, double? longitud, int? radioClienteMts, CancellationToken cancellationToken = default)
        {
            var radio = radioClienteMts ?? await ObtenerRadioGeocercaMtsAsync(tenantId, cancellationToken);

            if (clienteUbicacion is null || !latitud.HasValue || !longitud.HasValue)
                return new GeocercaResult(false, 0, radio);

            var distanciaKm = _geoService.CalcularDistancia(clienteUbicacion.Y, clienteUbicacion.X, latitud.Value, longitud.Value);
            var distanciaMts = Math.Round(distanciaKm * MetrosPorKm, 1);

            return new GeocercaResult(distanciaMts <= radio, distanciaMts, radio);
        }

        public async Task<int> ObtenerRadioGeocercaMtsAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => await GetIntParamAsync(tenantId, "RutaCobro.RadioGeocercaMts", 100, cancellationToken);

        public async Task<int> ObtenerTiempoMinimoVisitaMinutosAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => await GetIntParamAsync(tenantId, "RutaCobro.TiempoMinimoVisitaMinutos", 3, cancellationToken);

        public async Task<List<string>> ObtenerResultadosVisitaAsync(Guid tenantId, CancellationToken cancellationToken = default)
        {
            var param = await _context.ParametrosGenerales
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == "RutaCobro.ResultadosVisita", cancellationToken);

            if (param is null || string.IsNullOrWhiteSpace(param.Valor))
                return ["Atendido", "No atendido", "Pago acordado", "Dirección errónea"];

            try
            {
                return JsonSerializer.Deserialize<List<string>>(param.Valor) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }

        private async Task<int> GetIntParamAsync(Guid tenantId, string clave, int fallback, CancellationToken cancellationToken)
        {
            var param = await _context.ParametrosGenerales
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == clave, cancellationToken);

            return param is not null && int.TryParse(param.Valor, out var valor) ? valor : fallback;
        }
    }
}
