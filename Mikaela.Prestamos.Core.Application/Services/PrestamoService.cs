using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class PrestamoService : IPrestamoService
    {
        private readonly PrestamosDbContext _context;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IGestionCobranzaRepository _gestionCobranzaRepo;

        public PrestamoService(
            PrestamosDbContext context,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo,
            ICatalogoLookup catalogoLookup,
            IGestionCobranzaRepository gestionCobranzaRepo)
        {
            _context = context;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
            _catalogoLookup = catalogoLookup;
            _gestionCobranzaRepo = gestionCobranzaRepo;
        }

        public async Task<List<PrestamoListDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var query = _context.Prestamos
                .Include(p => p.Cliente)
                .Include(p => p.TipoPrestamo)
                .Include(p => p.Estado)
                .Include(p => p.Contrato)
                .Include(p => p.Moneda)
                .Include(p => p.GestionCobranza)
                    .ThenInclude(g => g!.Estado)
                .AsQueryable();

            if (!_currentUser.Permissions.Contains("Prestamos.ReadAll"))
            {
                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                query = query.Where(p => p.GestorId == _currentUser.UserId || (p.GestorId != null && ids.Contains(p.GestorId)));
            }

            var prestamos = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync(cancellationToken);

            return prestamos.Select(MapToListDto).ToList();
        }

        public async Task<PrestamoDetalleDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var prestamo = await _context.Prestamos
                .Include(p => p.Cliente)
                    .ThenInclude(c => c.TipoDocumento)
                .Include(p => p.TipoPrestamo)
                .Include(p => p.Estado)
                .Include(p => p.Moneda)
                .Include(p => p.Contrato)
                    .ThenInclude(c => c!.Firmas)
                .Include(p => p.PlanPagos)
                    .ThenInclude(pp => pp.EstadoCuota)
                .Include(p => p.Pagos.OrderByDescending(pg => pg.FechaPago).Take(5))
                    .ThenInclude(pg => pg.MetodoPago)
                .Include(p => p.Pagos.OrderByDescending(pg => pg.FechaPago).Take(5))
                    .ThenInclude(pg => pg.Moneda)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

            return prestamo is null ? null : MapToDetalleDto(prestamo);
        }

        public async Task<List<PrestamoListDto>> GetByClienteAsync(Guid clienteId, CancellationToken cancellationToken = default)
        {
            var query = _context.Prestamos
                .Include(p => p.Cliente)
                .Include(p => p.TipoPrestamo)
                .Include(p => p.Estado)
                .Include(p => p.Contrato)
                .Include(p => p.Moneda)
                .Where(p => p.ClienteId == clienteId);

            if (!_currentUser.Permissions.Contains("Prestamos.ReadAll"))
            {
                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                query = query.Where(p => p.GestorId == _currentUser.UserId || (p.GestorId != null && ids.Contains(p.GestorId)));
            }

            var prestamos = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync(cancellationToken);

            return prestamos.Select(MapToListDto).ToList();
        }

        public async Task<PrestamoDetalleDto?> AssignGestorAsync(Guid id, string gestorId, CancellationToken cancellationToken = default)
        {
            var prestamo = await GetByIdAsync(id, cancellationToken);
            if (prestamo is null) return null;

            var entity = await _context.Prestamos.FindAsync([id], cancellationToken);
            if (entity is null) return null;

            entity.GestorId = gestorId;
            entity.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return await GetByIdAsync(id, cancellationToken);
        }

        public async Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var prestamo = await _context.Prestamos
                .Include(p => p.GestionCobranza)
                    .ThenInclude(g => g!.Estado)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

            if (prestamo is null) return false;

            if (prestamo.GestionCobranza?.Estado?.Nombre != "PendienteDesembolso")
                throw new InvalidOperationException("Solo se puede cancelar un préstamo que no haya sido desembolsado");

            var estadoCancelado = await _catalogoLookup.GetByNameAsync<EstadoPrestamo>("Cancelado", cancellationToken);
            prestamo.EstadoId = estadoCancelado.Id;
            prestamo.UpdatedAt = DateTime.UtcNow;

            var estadoGestionCancelado = await _catalogoLookup.GetByNameAsync<EstadoGestionCobranza>("Cancelado", cancellationToken);
            prestamo.GestionCobranza.EstadoId = estadoGestionCancelado.Id;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static PrestamoListDto MapToListDto(Prestamo p)
        {
            return new PrestamoListDto
            {
                Id = p.Id,
                Codigo = p.Codigo,
                NumeroContrato = p.Contrato?.NumeroContrato ?? string.Empty,
                ClienteId = p.ClienteId,
                ClienteNombre = p.Cliente?.NombreCompleto ?? string.Empty,
                ClienteDocumento = p.Cliente?.NumeroDocumento ?? string.Empty,
                TipoPrestamoId = p.TipoPrestamoId,
                TipoPrestamoNombre = p.TipoPrestamo?.Nombre ?? string.Empty,
                MontoAprobado = p.MontoAprobado,
                TasaInteres = p.TasaInteres,
                PlazoMeses = p.PlazoMeses,
                FechaDesembolso = p.FechaDesembolso,
                FechaVencimiento = p.FechaVencimiento,
                SaldoPendiente = p.SaldoPendiente,
                SaldoCapital = p.SaldoCapital,
                EstadoId = p.EstadoId,
                EstadoNombre = p.Estado?.Nombre ?? string.Empty,
                MonedaId = p.MonedaId,
                MonedaCodigo = p.Moneda?.Codigo ?? string.Empty,
                MonedaSimbolo = p.Moneda?.Simbolo ?? string.Empty,
                GestorId = p.GestorId,
                GestionCobranzaEstadoNombre = p.GestionCobranza?.Estado?.Nombre,
                CreatedAt = p.CreatedAt,
            };
        }

        private static PrestamoDetalleDto MapToDetalleDto(Prestamo p)
        {
            return new PrestamoDetalleDto
            {
                Id = p.Id,
                Codigo = p.Codigo,
                SolicitudId = p.SolicitudId ?? Guid.Empty,
                ClienteId = p.ClienteId,
                ClienteNombre = p.Cliente?.NombreCompleto ?? string.Empty,
                ClienteDocumento = p.Cliente?.NumeroDocumento ?? string.Empty,
                ClienteTelefono = p.Cliente?.Telefono ?? string.Empty,
                ClienteDireccion = p.Cliente?.Direccion ?? string.Empty,
                TipoPrestamoId = p.TipoPrestamoId,
                TipoPrestamoNombre = p.TipoPrestamo?.Nombre ?? string.Empty,
                MontoAprobado = p.MontoAprobado,
                TasaInteres = p.TasaInteres,
                PlazoMeses = p.PlazoMeses,
                FechaDesembolso = p.FechaDesembolso,
                FechaVencimiento = p.FechaVencimiento,
                SaldoPendiente = p.SaldoPendiente,
                SaldoCapital = p.SaldoCapital,
                EstadoId = p.EstadoId,
                EstadoNombre = p.Estado?.Nombre ?? string.Empty,
                MonedaId = p.MonedaId,
                MonedaCodigo = p.Moneda?.Codigo ?? string.Empty,
                MonedaSimbolo = p.Moneda?.Simbolo ?? string.Empty,
                GestorId = p.GestorId,
                Contrato = p.Contrato is null ? null : new ContratoDto
                {
                    Id = p.Contrato.Id,
                    PrestamoId = p.Contrato.PrestamoId,
                    NumeroContrato = p.Contrato.NumeroContrato,
                    FechaFirma = p.Contrato.FechaFirma,
                    ContenidoHtml = p.Contrato.ContenidoHtml,
                    Firmas = p.Contrato.Firmas.Select(f => new FirmaDigitalDto
                    {
                        Id = f.Id,
                        ContratoId = f.ContratoId,
                        PersonaNombre = f.PersonaNombre,
                        Rol = f.Rol,
                        FechaFirma = f.FechaFirma,
                    }).ToList(),
                },
                PlanPagos = p.PlanPagos.Select(pp => new PlanPagoDto
                {
                    NumeroCuota = pp.NumeroCuota,
                    FechaVencimiento = pp.FechaVencimiento,
                    MontoCuota = pp.MontoCuota,
                    Capital = pp.Capital,
                    Interes = pp.Interes,
                    SaldoRestante = pp.SaldoRestante ?? 0,
                    EstadoCuotaId = pp.EstadoCuotaId,
                    EstadoCuotaNombre = pp.EstadoCuota?.Nombre ?? string.Empty,
                }).ToList(),
                UltimosPagos = p.Pagos.Select(pg => new PagoDto
                {
                    Id = pg.Id,
                    PrestamoId = pg.PrestamoId,
                    PlanPagoId = pg.PlanPagoId,
                    MontoPagado = pg.MontoPagado,
                    MonedaId = pg.MonedaId,
                    MonedaCodigo = pg.Moneda?.Codigo ?? string.Empty,
                    MonedaSimbolo = pg.Moneda?.Simbolo ?? string.Empty,
                    FechaPago = pg.FechaPago,
                    MetodoPagoId = pg.MetodoPagoId,
                    MetodoPagoNombre = pg.MetodoPago?.Nombre ?? string.Empty,
                    NumeroTransaccion = pg.NumeroTransaccion,
                    Notas = pg.Notas,
                    UsuarioRegistra = pg.UsuarioRegistra,
                    CreatedAt = pg.CreatedAt,
                }).ToList(),
                CreatedAt = p.CreatedAt,
            };
        }
    }
}
