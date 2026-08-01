using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class ZonaHorariaService : IZonaHorariaService
    {
        private const string ZonaHorariaDefault = "America/Costa_Rica";
        private const string ParamZonaHoraria = "Sistema.ZonaHoraria";

        private readonly PrestamosDbContext _context;

        public ZonaHorariaService(PrestamosDbContext context)
        {
            _context = context;
        }

        public async Task<TimeZoneInfo> ObtenerZonaHorariaAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
        {
            IQueryable<ParametroGeneral> query = tenantId.HasValue
                ? _context.ParametrosGenerales.IgnoreQueryFilters().Where(p => p.TenantId == tenantId.Value)
                : _context.ParametrosGenerales;

            var parametro = await query.FirstOrDefaultAsync(p => p.Clave == ParamZonaHoraria, cancellationToken);

            var nombre = string.IsNullOrWhiteSpace(parametro?.Valor) ? ZonaHorariaDefault : parametro!.Valor;
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(nombre);
            }
            catch (TimeZoneNotFoundException)
            {
                return CrearFallback();
            }
            catch (InvalidTimeZoneException)
            {
                return CrearFallback();
            }
        }

        public async Task<DateTime> ObtenerAhoraLocalAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
        {
            var tz = await ObtenerZonaHorariaAsync(tenantId, cancellationToken);
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
        }

        public async Task<DateTime> ObtenerHoyLocalAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
        {
            var ahoraLocal = await ObtenerAhoraLocalAsync(tenantId, cancellationToken);
            return ahoraLocal.Date;
        }

        public async Task<DateTime> ObtenerHoyInicioUtcAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
        {
            var hoyLocal = await ObtenerHoyLocalAsync(tenantId, cancellationToken);
            return TimeZoneInfo.ConvertTimeToUtc(hoyLocal, await ObtenerZonaHorariaAsync(tenantId, cancellationToken));
        }

        public async Task<DateTime> ConvertirLocalAUtoAsync(DateTime local, Guid? tenantId = null, CancellationToken cancellationToken = default)
        {
            var tz = await ObtenerZonaHorariaAsync(tenantId, cancellationToken);
            return TimeZoneInfo.ConvertTimeToUtc(local, tz);
        }

        public async Task<DateTime> ConvertirUtoALocalAsync(DateTime utc, Guid? tenantId = null, CancellationToken cancellationToken = default)
        {
            var tz = await ObtenerZonaHorariaAsync(tenantId, cancellationToken);
            return TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
        }

        private static TimeZoneInfo CrearFallback()
        {
            return TimeZoneInfo.CreateCustomTimeZone("UTC-06:00", TimeSpan.FromHours(-6), "UTC-06:00", "UTC-06:00");
        }
    }
}
