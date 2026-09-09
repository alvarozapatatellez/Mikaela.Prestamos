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

        public async Task<RutaVisita?> GetWithVisitasAsync(Guid id, CancellationToken cancellationToken = default)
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
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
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

        public async Task<(string GestorId, Guid? PrestamoId)?> GetGestorYPrestamoPorAgendaAsync(Guid agendaId, CancellationToken cancellationToken = default)
        {
            var resultado = await _dbSet
                .SelectMany(r => r.Visitas.Where(v => v.Id == agendaId),
                    (r, v) => new
                    {
                        r.GestorId,
                        PrestamoId = v.GestionCobranza != null
                            ? v.GestionCobranza.PrestamoId
                            : v.GestionCliente != null ? v.GestionCliente.PrestamoId : (Guid?)null,
                    })
                .FirstOrDefaultAsync(cancellationToken);

            if (resultado is null)
                return null;

            return (resultado.GestorId, resultado.PrestamoId);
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
    }
}
