using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class ManualTipoCambioProvider : ITipoCambioProvider
    {
        private readonly PrestamosDbContext _context;
        private readonly IZonaHorariaService _zonaHoraria;

        public ManualTipoCambioProvider(PrestamosDbContext context, IZonaHorariaService zonaHoraria)
        {
            _context = context;
            _zonaHoraria = zonaHoraria;
        }

        public async Task<TipoCambioResult> GetTasaAsync(Guid monedaOrigenId, Guid monedaDestinoId, Guid tenantId)
        {
            if (monedaOrigenId == monedaDestinoId)
                return new TipoCambioResult { Tasa = 1m, Fuente = "manual-misma-moneda" };

            var hoy = DateOnly.FromDateTime(await _zonaHoraria.ObtenerHoyLocalAsync(tenantId));
            var tasa = await _context.TiposCambio
                .Where(t => t.IsActive
                    && t.TenantId == tenantId
                    && t.MonedaOrigenId == monedaOrigenId
                    && t.MonedaDestinoId == monedaDestinoId
                    && t.FechaInicio <= hoy
                    && (t.FechaFin == null || t.FechaFin >= hoy))
                .OrderByDescending(t => t.FechaInicio)
                .Select(t => (decimal?)t.Tasa)
                .FirstOrDefaultAsync();

            if (tasa.HasValue)
                return new TipoCambioResult { Tasa = tasa.Value, Fuente = "manual" };

            var monedaBase = await _context.Monedas.FirstOrDefaultAsync(m => m.EsBase && m.IsActive);
            if (monedaBase != null && monedaOrigenId != monedaBase.Id && monedaDestinoId != monedaBase.Id)
            {
                var tasaOrigenBase = await _context.TiposCambio
                    .Where(t => t.IsActive && t.TenantId == tenantId
                        && t.MonedaOrigenId == monedaOrigenId && t.MonedaDestinoId == monedaBase.Id
                        && t.FechaInicio <= hoy && (t.FechaFin == null || t.FechaFin >= hoy))
                    .OrderByDescending(t => t.FechaInicio).Select(t => (decimal?)t.Tasa).FirstOrDefaultAsync();

                var tasaBaseDestino = await _context.TiposCambio
                    .Where(t => t.IsActive && t.TenantId == tenantId
                        && t.MonedaOrigenId == monedaBase.Id && t.MonedaDestinoId == monedaDestinoId
                        && t.FechaInicio <= hoy && (t.FechaFin == null || t.FechaFin >= hoy))
                    .OrderByDescending(t => t.FechaInicio).Select(t => (decimal?)t.Tasa).FirstOrDefaultAsync();

                if (tasaOrigenBase.HasValue && tasaBaseDestino.HasValue)
                    return new TipoCambioResult { Tasa = tasaOrigenBase.Value * tasaBaseDestino.Value, Fuente = "manual-indirecta" };
            }

            throw new InvalidOperationException($"No se encontro tipo de cambio manual para {monedaOrigenId} -> {monedaDestinoId} del tenant {tenantId}");
        }
    }
}
