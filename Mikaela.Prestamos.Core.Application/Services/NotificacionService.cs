using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class NotificacionService : INotificacionService
    {
        private readonly PrestamosDbContext _context;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;

        public NotificacionService(
            PrestamosDbContext context,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo)
        {
            _context = context;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
        }

        public async Task<NotificacionesResumenDto> ObtenerResumenAsync(int limite, CancellationToken cancellationToken = default)
        {
            var userId = _currentUser.UserId;

            var notificaciones = await _context.Notificaciones
                .Where(n => n.AuthUserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(limite)
                .ToListAsync(cancellationToken);

            var cuotasProximas = await ObtenerCuotasProximasMoraScopedAsync(cancellationToken);
            var noLeidas = await _context.Notificaciones
                .CountAsync(n => n.AuthUserId == userId && !n.Leida, cancellationToken);

            return new NotificacionesResumenDto
            {
                TotalNoLeidas = noLeidas,
                Notificaciones = notificaciones.Select(MapToDto).ToList(),
                CuotasProximasMora = cuotasProximas
            };
        }

        public async Task<int> ContarNoLeidasAsync(CancellationToken cancellationToken = default)
        {
            var userId = _currentUser.UserId;
            return await _context.Notificaciones
                .CountAsync(n => n.AuthUserId == userId && !n.Leida, cancellationToken);
        }

        public async Task<int> GenerarNotificacionesMoraAsync(CancellationToken cancellationToken = default)
        {
            var moraIds = (await _context.EstadosPrestamo
                .IgnoreQueryFilters()
                .Where(e => e.Nombre == "Mora")
                .Select(e => e.Id)
                .ToListAsync(cancellationToken))
                .ToHashSet();

            if (moraIds.Count == 0) return 0;

            var prestamos = await _context.Prestamos
                .IgnoreQueryFilters()
                .Where(p => moraIds.Contains(p.EstadoId))
                .Select(p => new { p.Id, p.Codigo, p.TenantId })
                .ToListAsync(cancellationToken);

            if (prestamos.Count == 0) return 0;

            var usuariosExistentes = (await _context.Notificaciones
                .IgnoreQueryFilters()
                .Where(n => n.Tipo == "Mora" && prestamos.Select(p => p.Id.ToString()).Contains(n.EntidadId))
                .Select(n => new { n.EntidadId, n.AuthUserId })
                .ToListAsync(cancellationToken))
                .ToHashSet();

            var tenantIds = prestamos.Select(p => p.TenantId).Distinct().ToList();
            var destinatarios = await _context.GestoresCobranza
                .IgnoreQueryFilters()
                .Where(g => tenantIds.Contains(g.TenantId))
                .Select(g => new { g.TenantId, g.AuthUserId })
                .ToListAsync(cancellationToken);

            var supervisores = await _context.Supervisores
                .IgnoreQueryFilters()
                .Where(s => tenantIds.Contains(s.TenantId))
                .Select(s => new { s.TenantId, s.AuthUserId })
                .ToListAsync(cancellationToken);

            destinatarios.AddRange(supervisores);

            var creadas = 0;

            foreach (var prestamo in prestamos)
            {
                var entidadId = prestamo.Id.ToString();
                var usuariosDelTenant = destinatarios
                    .Where(d => d.TenantId == prestamo.TenantId)
                    .Select(d => d.AuthUserId)
                    .Distinct();

                foreach (var userId in usuariosDelTenant)
                {
                    if (usuariosExistentes.Any(e => e.EntidadId == entidadId && e.AuthUserId == userId))
                        continue;

                    _context.Notificaciones.Add(new Notificacion
                    {
                        TenantId = prestamo.TenantId,
                        AuthUserId = userId,
                        Tipo = "Mora",
                        Titulo = $"Préstamo {prestamo.Codigo} en mora",
                        Mensaje = $"El préstamo {prestamo.Codigo} tiene cuotas vencidas y entró en estado de mora.",
                        EntidadId = entidadId,
                        CreatedBy = "system-mora"
                    });

                    creadas++;
                }
            }

            if (creadas > 0)
                await _context.SaveChangesAsync(cancellationToken);

            return creadas;
        }

        public async Task CrearAsync(Guid tenantId, string authUserId, string tipo, string titulo, string mensaje, string? entidadId, CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrEmpty(entidadId))
            {
                var existe = await _context.Notificaciones
                    .IgnoreQueryFilters()
                    .AnyAsync(n => n.AuthUserId == authUserId && n.Tipo == tipo && n.EntidadId == entidadId, cancellationToken);
                if (existe) return;
            }

            _context.Notificaciones.Add(new Notificacion
            {
                TenantId = tenantId,
                AuthUserId = authUserId,
                Tipo = tipo,
                Titulo = titulo,
                Mensaje = mensaje,
                EntidadId = entidadId,
                CreatedBy = "system"
            });

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task MarcarComoLeidaAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var userId = _currentUser.UserId;
            var notificacion = await _context.Notificaciones
                .FirstOrDefaultAsync(n => n.Id == id && n.AuthUserId == userId, cancellationToken);
            if (notificacion is null) return;

            notificacion.Leida = true;
            notificacion.FechaLectura = DateTime.UtcNow;
            notificacion.UpdatedAt = DateTime.UtcNow;
            notificacion.UpdatedBy = userId;
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task MarcarTodasComoLeidasAsync(CancellationToken cancellationToken = default)
        {
            var userId = _currentUser.UserId;
            var pendientes = await _context.Notificaciones
                .Where(n => n.AuthUserId == userId && !n.Leida)
                .ToListAsync(cancellationToken);
            if (pendientes.Count == 0) return;

            var ahora = DateTime.UtcNow;
            foreach (var notificacion in pendientes)
            {
                notificacion.Leida = true;
                notificacion.FechaLectura = ahora;
                notificacion.UpdatedAt = ahora;
                notificacion.UpdatedBy = userId;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        private async Task<List<CuotaProximaMoraDto>> ObtenerCuotasProximasMoraScopedAsync(CancellationToken cancellationToken)
        {
            var userId = _currentUser.UserId;
            var subordinateIds = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(userId, cancellationToken);
            var seeAll = _currentUser.Permissions.Contains("Cobranza.ReadAll");

            var gestorScope = new List<string> { userId };
            gestorScope.AddRange(subordinateIds);

            var now = DateTime.UtcNow;
            const int defaultGrace = 3;

            var estadosCuota = await _context.EstadosCuota
                .ToDictionaryAsync(e => e.Nombre, e => e.Id, cancellationToken);
            var pagadaId = estadosCuota.GetValueOrDefault("Pagada");

            var estadosTerminales = new[] { "Pagado", "Cancelado", "Castigado", "Refinanciado" };
            var estadosPrestamo = await _context.EstadosPrestamo
                .Where(e => estadosTerminales.Contains(e.Nombre))
                .Select(e => e.Id)
                .ToListAsync(cancellationToken);

            var cuotasVencidas = await _context.PlanesPago
                .Include(p => p.Prestamo).ThenInclude(p => p.Cliente)
                .Where(p => p.EstadoCuotaId != pagadaId
                    && p.FechaVencimiento < now
                    && !estadosPrestamo.Contains(p.Prestamo.EstadoId)
                    && (seeAll || (p.Prestamo.GestorId != null && gestorScope.Contains(p.Prestamo.GestorId))))
                .ToListAsync(cancellationToken);

            if (cuotasVencidas.Count == 0) return [];

            var grupos = cuotasVencidas
                .GroupBy(p => new { p.Prestamo.TenantId, ClasificacionId = p.Prestamo.Cliente.ClasificacionId })
                .ToList();

            var gestorNombres = await _context.GestoresCobranza
                .Select(g => new { g.AuthUserId, g.NombreCompleto })
                .ToDictionaryAsync(g => g.AuthUserId, g => g.NombreCompleto, cancellationToken);

            var resultado = new List<CuotaProximaMoraDto>();

            foreach (var grupo in grupos)
            {
                var tenantId = grupo.Key.TenantId;
                var clasificacionId = grupo.Key.ClasificacionId;
                var graceDays = await ObtenerDiasGraciaAsync(tenantId, clasificacionId, defaultGrace, cancellationToken);

                foreach (var cuota in grupo)
                {
                    var fechaEntradaMora = cuota.FechaVencimiento.AddDays(graceDays);
                    if (fechaEntradaMora < now) continue;

                    var diasVencido = Math.Max(0, (int)(now - cuota.FechaVencimiento).TotalDays);

                    resultado.Add(new CuotaProximaMoraDto
                    {
                        PrestamoId = cuota.PrestamoId,
                        PrestamoCodigo = cuota.Prestamo.Codigo,
                        Cliente = cuota.Prestamo.Cliente.NombreCompleto,
                        Gestor = cuota.Prestamo.GestorId is not null && gestorNombres.TryGetValue(cuota.Prestamo.GestorId, out var gestor) ? gestor : cuota.Prestamo.GestorId ?? string.Empty,
                        NumeroCuota = cuota.NumeroCuota,
                        MontoCuota = cuota.MontoCuota,
                        FechaVencimiento = cuota.FechaVencimiento,
                        DiasVencido = diasVencido,
                        DiasParaMora = Math.Max(0, (int)Math.Ceiling((fechaEntradaMora - now).TotalDays)),
                        FechaEntradaMora = fechaEntradaMora
                    });
                }
            }

            return resultado
                .OrderBy(c => c.FechaEntradaMora)
                .ThenBy(c => c.PrestamoCodigo)
                .ThenBy(c => c.NumeroCuota)
                .ToList();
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

        private static NotificacionDto MapToDto(Notificacion n)
        {
            return new NotificacionDto
            {
                Id = n.Id,
                Tipo = n.Tipo,
                Titulo = n.Titulo,
                Mensaje = n.Mensaje,
                Leida = n.Leida,
                CreatedAt = n.CreatedAt
            };
        }
    }
}
