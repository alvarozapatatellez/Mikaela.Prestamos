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
        private readonly IMoraService _moraService;

        public NotificacionService(
            PrestamosDbContext context,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo,
            IMoraService moraService)
        {
            _context = context;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
            _moraService = moraService;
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
                TotalNoLeidas = noLeidas + cuotasProximas.Count,
                Notificaciones = notificaciones.Select(MapToDto).ToList(),
                CuotasProximasMora = cuotasProximas
            };
        }

        public async Task<int> ContarNoLeidasAsync(CancellationToken cancellationToken = default)
        {
            var userId = _currentUser.UserId;
            var noLeidas = await _context.Notificaciones
                .CountAsync(n => n.AuthUserId == userId && !n.Leida, cancellationToken);
            var cuotasProximas = await ObtenerCuotasProximasMoraScopedAsync(cancellationToken);
            return noLeidas + cuotasProximas.Count;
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

            var existentes = (await _context.Notificaciones
                .IgnoreQueryFilters()
                .Where(n => n.Tipo == "Mora")
                .Select(n => n.EntidadId)
                .ToListAsync(cancellationToken))
                .Where(x => x is not null)
                .ToHashSet();

            var prestamos = await _context.Prestamos
                .IgnoreQueryFilters()
                .Where(p => moraIds.Contains(p.EstadoId) && p.GestorId != null && p.GestorId != "")
                .Select(p => new { p.Id, p.Codigo, p.GestorId, p.TenantId })
                .ToListAsync(cancellationToken);

            var creadas = 0;

            foreach (var prestamo in prestamos)
            {
                var entidadId = prestamo.Id.ToString();
                if (existentes.Contains(entidadId)) continue;

                _context.Notificaciones.Add(new Notificacion
                {
                    TenantId = prestamo.TenantId,
                    AuthUserId = prestamo.GestorId!,
                    Tipo = "Mora",
                    Titulo = $"Préstamo {prestamo.Codigo} en mora",
                    Mensaje = $"El préstamo {prestamo.Codigo} tiene cuotas vencidas y entró en estado de mora.",
                    EntidadId = entidadId,
                    CreatedBy = "system-mora"
                });

                creadas++;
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

            return await _moraService.ObtenerCuotasProximasMoraAsync(seeAll, gestorScope, cancellationToken);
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
