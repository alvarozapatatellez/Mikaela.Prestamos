using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public class RutaVisitaRepository : BaseRepository<RutaVisita>, IRutaVisitaRepository
    {
        public RutaVisitaRepository(PrestamosDbContext context) : base(context)
        {
        }

        public async Task<RutaVisita?> GetWithVisitasAsync(Guid id, bool conResumenPrestamo = false, CancellationToken cancellationToken = default)
        {
            IQueryable<RutaVisita> query = _dbSet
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
                        .ThenInclude(g => g!.Estado)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.GestionCliente)
                        .ThenInclude(g => g!.Cliente)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.GestionCliente)
                        .ThenInclude(g => g!.Prestamo)
                            .ThenInclude(p => p!.GestionCobranza)
                                .ThenInclude(gc => gc!.Estado)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.Registros)
                        .ThenInclude(r => r.TipoGestion);

            if (conResumenPrestamo)
            {
                query = query
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCobranza)
                            .ThenInclude(g => g!.Prestamo)
                                .ThenInclude(p => p!.TipoPrestamo)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCobranza)
                            .ThenInclude(g => g!.Prestamo)
                                .ThenInclude(p => p!.Estado)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCobranza)
                            .ThenInclude(g => g!.Prestamo)
                                .ThenInclude(p => p!.Moneda)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCobranza)
                            .ThenInclude(g => g!.Prestamo)
                                .ThenInclude(p => p!.PlanPagos.Where(pp => pp.EstadoCuota.Nombre != "Pagada"))
                                    .ThenInclude(pp => pp.EstadoCuota)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCliente)
                            .ThenInclude(g => g!.Prestamo)
                                .ThenInclude(p => p!.TipoPrestamo)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCliente)
                            .ThenInclude(g => g!.Prestamo)
                                .ThenInclude(p => p!.Estado)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCliente)
                            .ThenInclude(g => g!.Prestamo)
                                .ThenInclude(p => p!.Moneda)
                    .Include(r => r.Visitas)
                        .ThenInclude(v => v.GestionCliente)
                            .ThenInclude(g => g!.Prestamo)
                                .ThenInclude(p => p!.PlanPagos.Where(pp => pp.EstadoCuota.Nombre != "Pagada"))
                                    .ThenInclude(pp => pp.EstadoCuota);
            }

            return await query.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        }

        public async Task<RutaVisita?> GetByAgendaIdAsync(Guid agendaId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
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
                        .ThenInclude(g => g!.Estado)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.GestionCliente)
                        .ThenInclude(g => g!.Cliente)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.GestionCliente)
                        .ThenInclude(g => g!.Prestamo)
                            .ThenInclude(p => p!.GestionCobranza)
                                .ThenInclude(gc => gc!.Estado)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.Registros)
                        .ThenInclude(r => r.TipoGestion)
                .FirstOrDefaultAsync(r => r.Visitas.Any(v => v.Id == agendaId), cancellationToken);
        }

        public async Task<List<RutaVisita>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default)
        {
            return await _dbSet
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
                        .ThenInclude(g => g!.Estado)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.GestionCliente)
                        .ThenInclude(g => g!.Cliente)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.GestionCliente)
                        .ThenInclude(g => g!.Prestamo)
                            .ThenInclude(p => p!.GestionCobranza)
                                .ThenInclude(gc => gc!.Estado)
                .Include(r => r.Visitas)
                    .ThenInclude(v => v.Registros)
                        .ThenInclude(r => r.TipoGestion)
                .Where(r => r.GestorId == gestorId)
                .OrderByDescending(r => r.Fecha)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<RutaVisita>> GetByFechaAsync(DateOnly fecha, CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Include(r => r.EstadoRuta)
                .Include(r => r.Visitas)
                .Where(r => r.Fecha == fecha)
                .OrderBy(r => r.Nombre)
                .ToListAsync(cancellationToken);
        }

        public async Task<Dictionary<Guid, DateTime>> GetFechasVencimientoPendientesAsync(List<Guid> prestamoIds, CancellationToken cancellationToken = default)
        {
            if (prestamoIds.Count == 0)
                return new Dictionary<Guid, DateTime>();

            return await _context.PlanesPago
                .Where(p => prestamoIds.Contains(p.PrestamoId) && p.EstadoCuota.Nombre != "Pagada")
                .GroupBy(p => p.PrestamoId)
                .Select(g => new { PrestamoId = g.Key, Fecha = g.Min(p => p.FechaVencimiento) })
                .ToDictionaryAsync(x => x.PrestamoId, x => x.Fecha, cancellationToken);
        }
    }
}
