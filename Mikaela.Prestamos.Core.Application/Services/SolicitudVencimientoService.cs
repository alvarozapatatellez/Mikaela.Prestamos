using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class SolicitudVencimientoService : ISolicitudVencimientoService
    {
        private readonly PrestamosDbContext _context;
        private readonly IReglaNegocioService _reglaNegocioService;
        private readonly ITenantContext _tenantContext;

        public SolicitudVencimientoService(
            PrestamosDbContext context,
            IReglaNegocioService reglaNegocioService,
            ITenantContext tenantContext)
        {
            _context = context;
            _reglaNegocioService = reglaNegocioService;
            _tenantContext = tenantContext;
        }

        public async Task<int> VerificarYVencerSolicitudesAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId;
            if (tenantId is null) return 0;

            var estadosAtencion = new[] { "Borrador", "EnRevisión" };
            var estadoVencida = await _context.EstadosSolicitud
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.TenantId == tenantId.Value && e.Nombre == "Vencida", cancellationToken);

            if (estadoVencida is null) return 0;

            var solicitudes = await _context.SolicitudesCredito
                .Where(s => s.TenantId == tenantId.Value
                    && s.EstadoId != estadoVencida.Id
                    && estadosAtencion.Contains(s.Estado.Nombre))
                .ToListAsync(cancellationToken);

            var ahora = DateTime.UtcNow;
            var vencidas = 0;

            foreach (var s in solicitudes)
            {
                var diasVencimiento = await _reglaNegocioService.ObtenerValorAsync(
                    s.Cliente?.ClasificacionId, "Solicitud", "DiasVencimiento", 7, cancellationToken);

                var fechaLimite = s.CreatedAt.AddDays(diasVencimiento);
                if (ahora >= fechaLimite)
                {
                    s.EstadoId = estadoVencida.Id;
                    s.UpdatedAt = ahora;
                    s.UpdatedBy = "system-vencimiento";
                    vencidas++;
                }
            }

            if (vencidas > 0)
                await _context.SaveChangesAsync(cancellationToken);

            return vencidas;
        }
    }
}
