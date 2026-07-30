using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class MoraService : IMoraService
    {
        private readonly PrestamosDbContext _context;

        public MoraService(PrestamosDbContext context)
        {
            _context = context;
        }

        public async Task<int> VerificarMoraAsync(CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            const int defaultGrace = 3;

            var estadosCuota = await _context.EstadosCuota
                .IgnoreQueryFilters()
                .ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);

            var pagadaId = estadosCuota.GetValueOrDefault("Pagada");
            var vencidaId = estadosCuota.GetValueOrDefault("Vencida");

            if (vencidaId == Guid.Empty) return 0;

            var estadosTerminales = new[] { "Pagado", "Cancelado", "Castigado", "Refinanciado" };
            var estadosPrestamo = await _context.EstadosPrestamo
                .IgnoreQueryFilters()
                .Where(e => estadosTerminales.Contains(e.Nombre))
                .Select(e => e.Id)
                .ToListAsync(cancellationToken);

            var cuotasVencidas = await _context.PlanesPago
                .IgnoreQueryFilters()
                .Include(p => p.Prestamo).ThenInclude(p => p.Cliente)
                .Where(p => p.EstadoCuotaId != pagadaId
                    && p.FechaVencimiento < now
                    && !estadosPrestamo.Contains(p.Prestamo.EstadoId))
                .ToListAsync(cancellationToken);

            if (cuotasVencidas.Count == 0) return 0;

            var grupos = cuotasVencidas
                .GroupBy(p => new { p.Prestamo.TenantId, ClasificacionId = p.Prestamo.Cliente.ClasificacionId })
                .ToList();

            var prestamoIdsAActualizar = new HashSet<Guid>();
            var cuotasAActualizar = new List<PlanPago>();

            foreach (var grupo in grupos)
            {
                var tenantId = grupo.Key.TenantId;
                var clasificacionId = grupo.Key.ClasificacionId;
                var graceDays = await ObtenerDiasGraciaAsync(tenantId, clasificacionId, defaultGrace, cancellationToken);

                foreach (var cuota in grupo)
                {
                    if (cuota.FechaVencimiento.AddDays(graceDays) >= now) continue;
                    cuotasAActualizar.Add(cuota);
                    prestamoIdsAActualizar.Add(cuota.PrestamoId);
                }
            }

            if (prestamoIdsAActualizar.Count == 0) return 0;

            var estadoPrestamoMora = await _context.EstadosPrestamo
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(e => e.Nombre == "Mora", cancellationToken);

            var estadoGestionMora = await _context.EstadosGestionCobranza
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(e => e.Nombre == "EnMora", cancellationToken);

            if (estadoPrestamoMora is null || estadoGestionMora is null) return 0;

            foreach (var cuota in cuotasAActualizar)
            {
                cuota.EstadoCuotaId = vencidaId;
            }

            var prestamos = await _context.Prestamos
                .IgnoreQueryFilters()
                .Include(p => p.GestionCobranza)
                .Where(p => prestamoIdsAActualizar.Contains(p.Id))
                .ToListAsync(cancellationToken);

            foreach (var prestamo in prestamos)
            {
                prestamo.EstadoId = estadoPrestamoMora.Id;
                prestamo.UpdatedAt = now;
                prestamo.UpdatedBy = "system-mora";

                if (prestamo.GestionCobranza is not null)
                {
                    prestamo.GestionCobranza.EstadoId = estadoGestionMora.Id;
                    prestamo.GestionCobranza.UpdatedAt = now;
                    prestamo.GestionCobranza.UpdatedBy = "system-mora";
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            return prestamos.Count;
        }

        private async Task<int> ObtenerDiasGraciaAsync(Guid tenantId, Guid? clasificacionId, int defaultGrace, CancellationToken cancellationToken)
        {
            if (clasificacionId.HasValue)
            {
                var regla = await _context.ReglasNegocioClasificacion
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(r =>
                        r.TenantId == tenantId
                        && r.ClasificacionId == clasificacionId.Value
                        && r.Categoria == "Prestamo"
                        && r.Clave == "DiasGraciaMora",
                        cancellationToken);

                if (regla is not null && int.TryParse(regla.Valor, out var grace))
                    return grace;
            }

            var param = await _context.ParametrosGenerales
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p =>
                    p.TenantId == tenantId
                    && p.Clave == "Prestamo.DiasGraciaMora",
                    cancellationToken);

            if (param is not null && int.TryParse(param.Valor, out var graceFromParam))
                return graceFromParam;

            return defaultGrace;
        }
    }
}
