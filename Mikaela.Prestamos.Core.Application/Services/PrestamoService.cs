using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;
using Npgsql;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class PrestamoService : IPrestamoService
    {
        private readonly PrestamosDbContext _context;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IGestionCobranzaRepository _gestionCobranzaRepo;
        private readonly IGestorCobranzaRepository _gestorCobranzaRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IContratoTemplateRepository _contratoTemplateRepo;
        private readonly ITenantContext _tenantContext;
        private readonly IReglaNegocioService _reglaNegocioService;
        private readonly IConsecutivoService _consecutivoService;
        private readonly IContratoHtmlService _contratoHtmlService;
        private readonly INotificacionService _notificacionService;

        public PrestamoService(
            PrestamosDbContext context,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo,
            ICatalogoLookup catalogoLookup,
            IGestionCobranzaRepository gestionCobranzaRepo,
            IGestorCobranzaRepository gestorCobranzaRepo,
            IUnitOfWork unitOfWork,
            IContratoTemplateRepository contratoTemplateRepo,
            ITenantContext tenantContext,
            IReglaNegocioService reglaNegocioService,
            IConsecutivoService consecutivoService,
            INotificacionService notificacionService,
            IContratoHtmlService contratoHtmlService)
        {
            _context = context;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
            _catalogoLookup = catalogoLookup;
            _gestionCobranzaRepo = gestionCobranzaRepo;
            _gestorCobranzaRepo = gestorCobranzaRepo;
            _unitOfWork = unitOfWork;
            _contratoTemplateRepo = contratoTemplateRepo;
            _tenantContext = tenantContext;
            _reglaNegocioService = reglaNegocioService;
            _consecutivoService = consecutivoService;
            _notificacionService = notificacionService;
            _contratoHtmlService = contratoHtmlService;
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

        /// <summary>
        /// Listado paginado y filtrado para la interfaz de administración. La búsqueda
        /// coincide con código, nombre del cliente o documento (ILIKE en base de datos,
        /// no en memoria). El recorte por permisos es el mismo del listado completo.
        /// </summary>
        public async Task<PrestamoListPagedDto> GetAllPagedAsync(PrestamoFiltrosDto filtros, CancellationToken cancellationToken = default)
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

            if (!string.IsNullOrWhiteSpace(filtros.Buscar))
            {
                var patron = $"%{filtros.Buscar.Trim()}%";
                query = query.Where(p =>
                    EF.Functions.ILike(p.Codigo, patron) ||
                    EF.Functions.ILike(p.Cliente!.NombreCompleto, patron) ||
                    EF.Functions.ILike(p.Cliente!.NumeroDocumento, patron));
            }

            if (filtros.ClienteId.HasValue)
                query = query.Where(p => p.ClienteId == filtros.ClienteId.Value);

            if (filtros.EstadoId.HasValue)
                query = query.Where(p => p.EstadoId == filtros.EstadoId.Value);

            if (filtros.GestorId.HasValue)
                query = query.Where(p => p.GestorId == filtros.GestorId.Value.ToString());

            var pagina = Math.Max(1, filtros.Pagina);
            var tamanoPagina = Math.Clamp(filtros.TamanoPagina, 1, 200);

            var totalRegistros = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return new PrestamoListPagedDto
            {
                Items = items.Select(MapToListDto).ToList(),
                Pagina = pagina,
                TamanoPagina = tamanoPagina,
                TotalRegistros = totalRegistros,
                TotalPaginas = totalRegistros == 0 ? 1 : (int)Math.Ceiling(totalRegistros / (double)tamanoPagina),
            };
        }

        public async Task<SolicitudCreditoDto?> RefinanciarAsync(Guid prestamoId, CrearRefinanciacionRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var prestamo = await _context.Prestamos
                .Include(p => p.Cliente)
                    .ThenInclude(c => c!.TipoDocumento)
                .Include(p => p.TipoCuota)
                .Include(p => p.Estado)
                .Include(p => p.Moneda)
                .FirstOrDefaultAsync(p => p.Id == prestamoId, cancellationToken);

            if (prestamo is null)
                throw new InvalidOperationException("Préstamo no encontrado");

            if (prestamo.Estado?.Nombre is not "Activo" and not "Mora")
                throw new InvalidOperationException("Solo se pueden refinanciar préstamos activos o en mora");

            var cliente = prestamo.Cliente ?? throw new InvalidOperationException("Cliente del préstamo no encontrado");
            var tenantId = _tenantContext.TenantId ?? prestamo.TenantId;
            var estadoBorrador = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("Borrador", cancellationToken);
            var codigoSolicitud = await _consecutivoService.GenerarSiguienteParaEntidadAsync("SolicitudCredito", cancellationToken);
            var diasVencimiento = await _reglaNegocioService.ObtenerValorAsync(cliente.ClasificacionId, "Solicitud", "DiasVencimiento", 7, cancellationToken);

            // El método y el tipo de tasa de la renovación los definen los parámetros
            // de cálculo de la empresa, igual que en una solicitud nueva.
            var (metodoInteresResuelto, tipoTasaResuelta) = await ResolverParametrosCalculoAsync(request.TasaInteres, cliente.ClasificacionId, cancellationToken);

            var solicitud = new SolicitudCredito
            {
                TenantId = tenantId,
                CodigoSolicitud = codigoSolicitud,
                TipoOperacion = SolicitudCreditoTipoOperacion.Renovacion,
                ClienteId = prestamo.ClienteId,
                PrestamoId = prestamo.Id,
                NombreSolicitante = cliente.NombreCompleto,
                TipoDocumentoId = cliente.TipoDocumentoId,
                NumeroDocumento = cliente.NumeroDocumento,
                Direccion = cliente.Direccion,
                Telefono = cliente.Telefono,
                Email = cliente.Email,
                MontoSolicitado = request.MontoSolicitado,
                TipoCuotaId = request.TipoCuotaId,
                Plazo = request.Plazo,
                TasaInteres = request.TasaInteres,
                TipoTasa = tipoTasaResuelta,
                MetodoInteres = metodoInteresResuelto,
                FrecuenciaPago = ObtenerFrecuenciaPagoDesdeDiasPeriodo(prestamo.TipoCuota?.DiasPeriodo),
                MonedaId = request.MonedaId,
                TipoPrestamoId = request.TipoPrestamoId,
                EstadoId = estadoBorrador.Id,
                GestorId = prestamo.GestorId,
                CreatedBy = userId,
            };

            _context.SolicitudesCredito.Add(solicitud);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new SolicitudCreditoDto
            {
                Id = solicitud.Id,
                CodigoSolicitud = solicitud.CodigoSolicitud,
                TipoOperacion = solicitud.TipoOperacion,
                ClienteId = solicitud.ClienteId,
                ClienteNombre = solicitud.NombreSolicitante,
                ClienteDocumento = solicitud.NumeroDocumento,
                PrestamoId = solicitud.PrestamoId,
                MontoSolicitado = solicitud.MontoSolicitado,
                TipoCuotaId = solicitud.TipoCuotaId,
                Plazo = solicitud.Plazo,
                TasaInteres = solicitud.TasaInteres,
                TipoTasa = solicitud.TipoTasa,
                MetodoInteres = solicitud.MetodoInteres,
                FrecuenciaPago = solicitud.FrecuenciaPago,
                MonedaId = solicitud.MonedaId,
                TipoPrestamoId = solicitud.TipoPrestamoId,
                EstadoId = solicitud.EstadoId,
                EstadoNombre = estadoBorrador.Nombre,
                GestorId = solicitud.GestorId,
                CreatedAt = solicitud.CreatedAt,
            };
        }

        public async Task<PrestamoDetalleDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var prestamo = await _context.Prestamos
                .Include(p => p.Cliente)
                    .ThenInclude(c => c.TipoDocumento)
                .Include(p => p.TipoPrestamo)
                .Include(p => p.TipoCuota)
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
                .Include(p => p.SolicitudCredito)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

            return prestamo is null ? null : MapToDetalleDto(prestamo);
        }

        public async Task<PrestamoDetalleDto?> GetDetalleResumenAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var prestamo = await _context.Prestamos
                .Include(p => p.Cliente)
                .Include(p => p.TipoPrestamo)
                .Include(p => p.Estado)
                .Include(p => p.Moneda)
                .Include(p => p.PlanPagos)
                    .ThenInclude(pp => pp.EstadoCuota)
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
            var prestamo = await _context.Prestamos
                .Include(p => p.GestionCobranza)
                .Include(p => p.Cliente)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
            if (prestamo is null) return null;

            prestamo.GestorId = gestorId;
            prestamo.UpdatedAt = DateTime.UtcNow;

            if (prestamo.GestionCobranza is not null)
            {
                var gestor = await _gestorCobranzaRepo.GetAllAsync(g => g.AuthUserId == gestorId, cancellationToken);
                var gestorCobranza = gestor.FirstOrDefault();
                prestamo.GestionCobranza.GestorId = gestorId;
                prestamo.GestionCobranza.GestorNombre = gestorCobranza?.NombreCompleto ?? gestorId;
                prestamo.GestionCobranza.GestorCobranzaId = gestorCobranza?.Id;
                prestamo.GestionCobranza.UpdatedAt = DateTime.UtcNow;
            }

            _context.Prestamos.Update(prestamo);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (!string.IsNullOrEmpty(gestorId))
            {
                var tenantId = _tenantContext.TenantId ?? Guid.Empty;
                await _notificacionService.CrearAsync(
                    tenantId,
                    gestorId,
                    "GestorAsignado",
                    $"Préstamo asignado - {prestamo.Codigo}",
                    $"Se te asignó el préstamo {prestamo.Codigo} del cliente {prestamo.Cliente?.NombreCompleto ?? "N/A"}.",
                    prestamo.Id.ToString(),
                    cancellationToken);
            }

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

            if (prestamo.SolicitudCreditoId.HasValue)
            {
                var estadoSolicitudCancelado = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("Cancelado", cancellationToken);
                var solicitud = await _context.SolicitudesCredito.FindAsync([prestamo.SolicitudCreditoId.Value], cancellationToken);
                if (solicitud is not null)
                {
                    solicitud.EstadoId = estadoSolicitudCancelado.Id;
                    solicitud.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        /// <summary>
        /// Recalcula el plan de pago de un préstamo.
        ///
        /// Con solicitud de crédito: regenera el plan completo con el modelo de la solicitud
        /// y vuelve a aplicar los pagos en orden (comportamiento original).
        ///
        /// Sin solicitud (cartera importada): solo mueve las fechas de las cuotas no pagadas
        /// saltando los días que no se cobra, sin tocar montos ni pagos; las cuotas pagadas
        /// conservan su fecha histórica.
        ///
        /// Los días que no se cobra se resuelven con precedencia: valor propio del préstamo
        /// (DiasExcluidosJson) → solicitud → parámetro general Cartera.DiasNoCobro.
        /// El parámetro opcional <paramref name="diasExcluidos"/> escribe el valor propio
        /// del préstamo (una lista vacía significa explícitamente "no excluye ningún día").
        /// </summary>
        public async Task<PrestamoDetalleDto?> RecalcularPlanPagoAsync(Guid id, List<int>? diasExcluidos = null, bool limpiarDiasPropios = false, CancellationToken cancellationToken = default)
        {
            // Igual que en GenerarContratoAsync: el circuito de Blazor Server acumula
            // entidades entre operaciones; un tracker sucio reintenta deletes de filas
            // ya eliminadas y tira "expected 1 row(s), affected 0".
            _context.ChangeTracker.Clear();

            var prestamo = await _context.Prestamos
                .Include(p => p.PlanPagos)
                .Include(p => p.Contrato)
                .Include(p => p.Pagos)
                .Include(p => p.TipoPrestamo)
                .Include(p => p.Cliente)
                .Include(p => p.Estado)
                .Include(p => p.Moneda)
                .Include(p => p.TipoCuota)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

            if (prestamo is null) return null;

            var solicitud = prestamo.SolicitudCreditoId.HasValue
                ? await _context.SolicitudesCredito
                    .Include(s => s.TipoPrestamo)
                    .Include(s => s.BienesGarantia)
                    .FirstOrDefaultAsync(s => s.Id == prestamo.SolicitudCreditoId, cancellationToken)
                : null;

            // El valor propio del préstamo manda; "[]" (lista vacía) significa explícitamente
            // que este préstamo no excluye ningún día aunque el parámetro general diga otra cosa.
            if (limpiarDiasPropios)
                prestamo.DiasExcluidosJson = null;
            else if (diasExcluidos is not null)
                prestamo.DiasExcluidosJson = System.Text.Json.JsonSerializer.Serialize(
                    diasExcluidos.Distinct().OrderBy(d => d).ToList());

            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var diasJson = !string.IsNullOrWhiteSpace(prestamo.DiasExcluidosJson)
                ? prestamo.DiasExcluidosJson
                : !string.IsNullOrWhiteSpace(solicitud?.DiasExcluidosJson)
                    ? solicitud.DiasExcluidosJson
                    : (await _context.ParametrosGenerales.AsNoTracking()
                        .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == "Cartera.DiasNoCobro", cancellationToken))?.Valor;
            var diasNoCobro = AmortizacionHelper.LeerDiasNoCobro(diasJson);

            var estadoPendiente = await _catalogoLookup.GetByNameAsync<EstadoCuota>("Pendiente", cancellationToken);
            var estadoPagada = await _catalogoLookup.GetByNameAsync<EstadoCuota>("Pagada", cancellationToken);
            var estadoParcial = await _catalogoLookup.GetByNameAsync<EstadoCuota>("Parcial", cancellationToken);

            var tipoCuota = prestamo.TipoCuotaId is not null
                ? await _context.Set<TipoCuota>().FindAsync([prestamo.TipoCuotaId], cancellationToken)
                : null;
            var diasPorPeriodo = tipoCuota?.DiasPeriodo ?? 30;
            var periodosPorAnio = tipoCuota?.PeriodosPorAnio ?? 12;

            using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

            try
            {
                if (solicitud is null)
                {
                    RecalcularFechasPlanImportado(prestamo, diasPorPeriodo, diasNoCobro, estadoPagada.Id);

                    // Los importados nacen sin contrato: al recalcular se genera con la
                    // plantilla activa si aún no tiene uno.
                    if (prestamo.Contrato is null)
                    {
                        var planImportado = prestamo.PlanPagos.OrderBy(c => c.NumeroCuota).ToList();
                        var htmlImportado = await _contratoHtmlService.GenerarHtmlAsync(prestamo, planImportado, null, cancellationToken);
                        var numeroContrato = await _consecutivoService.GenerarSiguienteParaEntidadAsync("Contrato", cancellationToken);
                        prestamo.Contrato = new Contrato
                        {
                            TenantId = prestamo.TenantId,
                            PrestamoId = prestamo.Id,
                            NumeroContrato = numeroContrato,
                            FechaFirma = DateTime.UtcNow,
                            ContenidoHtml = htmlImportado,
                            CreatedBy = _currentUser.UserId,
                        };
                    }
                }
                else
                {
                var planesViejos = prestamo.PlanPagos.ToList();
                var pagoCuotasViejos = await _context.Set<PagoCuota>()
                    .Where(pc => planesViejos.Select(pp => pp.Id).Contains(pc.PlanPagoId))
                    .ToListAsync(cancellationToken);

                _context.RemoveRange(pagoCuotasViejos);
                foreach (var pago in prestamo.Pagos)
                    pago.PlanPagoId = null;

                _context.PlanesPago.RemoveRange(planesViejos);
                await _context.SaveChangesAsync(cancellationToken);

                var nuevosPagos = AmortizacionHelper.CalcularAmortizacion(
                    tenantId,
                    prestamo.Id,
                    prestamo.MontoAprobado,
                    prestamo.TasaInteres,
                    prestamo.PlazoMeses,
                    diasPorPeriodo,
                    periodosPorAnio,
                    prestamo.FechaDesembolso,
                    estadoPendiente.Id,
                    solicitud.MetodoInteres,
                    solicitud.TipoTasa,
                    diasNoCobro,
                    AmortizacionHelper.DeserializarDias(solicitud.DiasEspecificosJson)
                );

                var cuotasOrdenadas = nuevosPagos.OrderBy(c => c.NumeroCuota).ToList();
                var aplicadoPorCuota = cuotasOrdenadas.ToDictionary(c => c.Id, _ => 0m);
                var nuevasPagoCuotas = new List<PagoCuota>();
                var idxCuota = 0;

                foreach (var pago in prestamo.Pagos.OrderBy(p => p.FechaPago).ToList())
                {
                    if (pago.Anulado) continue;

                    var montoRestante = pago.MontoPagado;
                    while (montoRestante > 0 && idxCuota < cuotasOrdenadas.Count)
                    {
                        var cuota = cuotasOrdenadas[idxCuota];
                        var aplicar = Math.Min(montoRestante, cuota.MontoCuota - aplicadoPorCuota[cuota.Id]);
                        if (aplicar <= 0)
                        {
                            idxCuota++;
                            continue;
                        }

                        if (pago.PlanPagoId is null)
                            pago.PlanPagoId = cuota.Id;

                        nuevasPagoCuotas.Add(new PagoCuota
                        {
                            Id = Guid.NewGuid(),
                            TenantId = tenantId,
                            PagoId = pago.Id,
                            PlanPagoId = cuota.Id,
                            NumeroCuota = cuota.NumeroCuota,
                            MontoAplicado = aplicar,
                            EstadoAnterior = "Pendiente",
                            EstadoNuevo = aplicar + aplicadoPorCuota[cuota.Id] >= cuota.MontoCuota ? "Pagada" : "Parcial",
                        });

                        aplicadoPorCuota[cuota.Id] += aplicar;
                        montoRestante -= aplicar;
                        if (aplicadoPorCuota[cuota.Id] >= cuota.MontoCuota) idxCuota++;
                    }
                }

                var saldoRestante = prestamo.MontoAprobado;
                foreach (var cuota in cuotasOrdenadas)
                {
                    var aplicado = aplicadoPorCuota[cuota.Id];
                    cuota.EstadoCuotaId = aplicado >= cuota.MontoCuota
                        ? estadoPagada.Id
                        : aplicado > 0
                            ? estadoParcial?.Id ?? estadoPendiente.Id
                            : estadoPendiente.Id;

                    saldoRestante -= cuota.Capital;
                    cuota.SaldoRestante = saldoRestante < 0 ? 0 : Math.Round(saldoRestante, 2);
                }

                await _unitOfWork.AddRangeAsync(nuevosPagos, cancellationToken);
                if (nuevasPagoCuotas.Count > 0)
                    _context.Set<PagoCuota>().AddRange(nuevasPagoCuotas);
                await _context.SaveChangesAsync(cancellationToken);

                prestamo.SaldoPendiente = nuevosPagos
                    .Where(c => c.EstadoCuotaId != estadoPagada.Id)
                    .Sum(c => c.EstadoCuotaId == estadoParcial?.Id
                        ? (c.SaldoRestante ?? c.MontoCuota)
                        : c.MontoCuota);
                prestamo.SaldoCapital = nuevosPagos.Where(c => c.EstadoCuotaId != estadoPagada.Id).Sum(c => c.Capital);
                prestamo.FechaVencimiento = nuevosPagos.LastOrDefault()?.FechaVencimiento ?? prestamo.FechaVencimiento;
                prestamo.UpdatedAt = DateTime.UtcNow;

                var nuevoContratoHtml = await GenerarContratoHtmlParaRecalculoAsync(solicitud, prestamo, nuevosPagos, cancellationToken);
                if (prestamo.Contrato is not null)
                {
                    prestamo.Contrato.ContenidoHtml = nuevoContratoHtml;
                    prestamo.Contrato.UpdatedAt = DateTime.UtcNow;
                }
                }

                await _context.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitAsync(transaction, cancellationToken);
            }
            catch
            {
                await _unitOfWork.RollbackAsync(transaction, cancellationToken);
                throw;
            }

            return await GetByIdAsync(id, cancellationToken);
        }

        /// <summary>
        /// Recalcula solo las fechas del plan de un préstamo importado (sin solicitud):
        /// reconstruye la secuencia de vencimientos desde el desembolso saltando los días
        /// que no se cobra y la asigna por posición. Las cuotas pagadas conservan su fecha
        /// histórica; a las demás se les garantiza una fecha posterior a la última asignada
        /// para que el plan no quede desordenado. Los montos, pagos y saldos no se tocan.
        /// </summary>
        private static void RecalcularFechasPlanImportado(Prestamo prestamo, int diasPorPeriodo, List<int>? diasExcluidos, Guid estadoPagadaId)
        {
            var cuotas = prestamo.PlanPagos.OrderBy(c => c.NumeroCuota).ToList();
            if (cuotas.Count == 0)
                return;

            // Igual que AmortizacionHelper.CalcularFechas: los días excluidos solo aplican
            // a cuotas diarias.
            var excluidos = diasPorPeriodo == 1 ? diasExcluidos : null;

            var fechas = new DateTime[cuotas.Count];
            var fecha = prestamo.FechaDesembolso;
            for (var i = 0; i < cuotas.Count; i++)
            {
                fecha = AvanzarPeriodo(fecha, diasPorPeriodo);
                if (excluidos is { Count: > 0 })
                    while (excluidos.Contains((int)fecha.DayOfWeek))
                        fecha = fecha.AddDays(1);
                fechas[i] = fecha;
            }

            var ultimaAsignada = DateTime.MinValue;
            for (var i = 0; i < cuotas.Count; i++)
            {
                var cuota = cuotas[i];

                if (cuota.EstadoCuotaId == estadoPagadaId)
                {
                    if (cuota.FechaVencimiento > ultimaAsignada)
                        ultimaAsignada = cuota.FechaVencimiento;
                    continue;
                }

                var nueva = fechas[i];
                if (nueva <= ultimaAsignada)
                    nueva = SiguienteVencimiento(ultimaAsignada, diasPorPeriodo, excluidos);

                cuota.FechaVencimiento = nueva;
                ultimaAsignada = nueva;
            }

            prestamo.FechaVencimiento = ultimaAsignada != DateTime.MinValue ? ultimaAsignada : prestamo.FechaVencimiento;
            prestamo.UpdatedAt = DateTime.UtcNow;
        }

        private static DateTime AvanzarPeriodo(DateTime fecha, int diasPorPeriodo) => diasPorPeriodo switch
        {
            1 => fecha.AddDays(1),
            7 => fecha.AddDays(7),
            15 => fecha.AddDays(15),
            30 => fecha.AddMonths(1),
            _ => fecha.AddDays(diasPorPeriodo > 0 ? diasPorPeriodo : 30),
        };

        /// <summary>Un período hacia adelante desde una fecha dada, saltando los días excluidos.</summary>
        private static DateTime SiguienteVencimiento(DateTime fecha, int diasPorPeriodo, List<int>? excluidos)
        {
            var siguiente = AvanzarPeriodo(fecha, diasPorPeriodo);
            if (excluidos is { Count: > 0 } && diasPorPeriodo == 1)
                while (excluidos.Contains((int)siguiente.DayOfWeek))
                    siguiente = siguiente.AddDays(1);
            return siguiente;
        }

        /// <summary>
        /// Regenera los contratos de TODOS los préstamos con los parámetros vigentes:
        /// actualiza el HTML de los que ya tienen contrato y crea el contrato (con su
        /// número) de los que no. Los parámetros de contrato se leen una sola vez.
        /// </summary>
        public async Task<(int Actualizados, int Creados)> RegenerarContratosMasivoAsync(CancellationToken cancellationToken = default)
        {
            _context.ChangeTracker.Clear();
            var valores = await _contratoHtmlService.CargarValoresAsync(cancellationToken);

            var prestamos = await _context.Prestamos
                .Include(p => p.PlanPagos)
                .Include(p => p.Cliente)
                .Include(p => p.TipoCuota)
                .Include(p => p.TipoPrestamo)
                .Include(p => p.Contrato)
                .Include(p => p.Estado)
                .Include(p => p.Moneda)
                .Include(p => p.GestionCobranza)
                    .ThenInclude(g => g!.Estado)
                .Include(p => p.SolicitudCredito)
                    .ThenInclude(s => s!.TipoPrestamo)
                .Include(p => p.SolicitudCredito)
                    .ThenInclude(s => s!.BienesGarantia)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var actualizados = 0;
            var creados = 0;

            // Los números de contrato faltantes se asignan en UNA sola operación: llamar
            // al generador por cada préstamo hace chocar las instancias rastreadas de la
            // fila del consecutivo dentro del mismo DbContext.
            var faltantes = prestamos.Count(p => p.Contrato is null);
            List<string> numerosFaltantes = [];
            if (faltantes > 0)
            {
                _context.ChangeTracker.Clear();
                numerosFaltantes = await _consecutivoService.GenerarSiguientesParaEntidadAsync("Contrato", faltantes, cancellationToken);
                _context.ChangeTracker.Clear();
            }

            foreach (var prestamo in prestamos)
            {
                var planPagos = prestamo.PlanPagos.OrderBy(c => c.NumeroCuota).ToList();
                var html = await _contratoHtmlService.GenerarHtmlAsync(prestamo, planPagos, prestamo.SolicitudCredito, valores, cancellationToken);

                if (prestamo.Contrato is not null)
                {
                    var filas = await _context.Database.ExecuteSqlRawAsync(
                        "UPDATE prestamos.contratos SET contenido_html = @html, updated_at = @ahora, updated_by = @usuario WHERE id = @id",
                        new NpgsqlParameter("@html", html),
                        new NpgsqlParameter("@ahora", DateTime.UtcNow),
                        new NpgsqlParameter("@usuario", (object?)_currentUser.UserId ?? "system"),
                        new NpgsqlParameter("@id", prestamo.Contrato.Id));

                    // Fila fantasma (copias divergentes compartida/dedicada): se reinserta
                    // conservando su número de contrato.
                    if (filas > 0)
                    {
                        actualizados++;
                        continue;
                    }

                    _context.Contratos.Add(new Contrato
                    {
                        Id = Guid.NewGuid(),
                        TenantId = prestamo.TenantId,
                        PrestamoId = prestamo.Id,
                        NumeroContrato = prestamo.Contrato.NumeroContrato,
                        FechaFirma = DateTime.UtcNow,
                        ContenidoHtml = html,
                        CreatedBy = _currentUser.UserId,
                    });
                    await _context.SaveChangesAsync(cancellationToken);
                    creados++;
                    continue;
                }

                var numeroContrato = numerosFaltantes[creados];
                _context.Contratos.Add(new Contrato
                {
                    Id = Guid.NewGuid(),
                    TenantId = prestamo.TenantId,
                    PrestamoId = prestamo.Id,
                    NumeroContrato = numeroContrato,
                    FechaFirma = DateTime.UtcNow,
                    ContenidoHtml = html,
                    CreatedBy = _currentUser.UserId,
                });
                await _context.SaveChangesAsync(cancellationToken);
                creados++;
            }

            return (actualizados, creados);
        }

        /// <summary>
        /// Genera (o regenera) el contrato del préstamo con la plantilla activa. Para
        /// préstamos de cartera importada, que nacen sin contrato, crea el registro con
        /// su número de contrato; si ya existe, actualiza el contenido HTML.
        ///
        /// Todo se hace sin tracking: la fila del préstamo no se modifica y el UPDATE del
        /// contrato se hace por SQL directo con fallback a reinsertar. Con las bases
        /// compartida/dedicada del tenant con copias divergentes, un UPDATE de EF sobre
        /// una entidad rastreada puede fallar aunque la lectura la haya encontrado.
        /// </summary>
        public async Task<PrestamoDetalleDto?> GenerarContratoAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _context.ChangeTracker.Clear();

            var prestamo = await _context.Prestamos
                .Include(p => p.PlanPagos)
                .Include(p => p.Cliente)
                .Include(p => p.TipoCuota)
                .Include(p => p.TipoPrestamo)
                .Include(p => p.Estado)
                .Include(p => p.Moneda)
                .Include(p => p.GestionCobranza)
                    .ThenInclude(g => g!.Estado)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
            if (prestamo is null) return null;

            var solicitud = prestamo.SolicitudCreditoId.HasValue
                ? await _context.SolicitudesCredito
                    .Include(s => s.TipoPrestamo)
                    .Include(s => s.BienesGarantia)
                    .FirstOrDefaultAsync(s => s.Id == prestamo.SolicitudCreditoId, cancellationToken)
                : null;

            var planPagos = prestamo.PlanPagos.OrderBy(c => c.NumeroCuota).ToList();
            var html = await _contratoHtmlService.GenerarHtmlAsync(prestamo, planPagos, solicitud, cancellationToken);

            // Sin Include(Contrato): la existencia se consulta aparte para que el estado
            // del change tracker no dependa de un join con la otra tabla.
            var contratoExistente = await _context.Contratos
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.PrestamoId == id, cancellationToken);

            if (contratoExistente is null)
            {
                var numeroContrato = await _consecutivoService.GenerarSiguienteParaEntidadAsync("Contrato", cancellationToken);
                _context.Contratos.Add(new Contrato
                {
                    Id = Guid.NewGuid(),
                    TenantId = prestamo.TenantId,
                    PrestamoId = prestamo.Id,
                    NumeroContrato = numeroContrato,
                    FechaFirma = DateTime.UtcNow,
                    ContenidoHtml = html,
                    CreatedBy = _currentUser.UserId,
                });
                await _context.SaveChangesAsync(cancellationToken);
            }
            else
            {
                var filas = await _context.Database.ExecuteSqlRawAsync(
                    "UPDATE prestamos.contratos SET contenido_html = @html, updated_at = @ahora, updated_by = @usuario WHERE id = @id",
                    new NpgsqlParameter("@html", html),
                    new NpgsqlParameter("@ahora", DateTime.UtcNow),
                    new NpgsqlParameter("@usuario", (object?)_currentUser.UserId ?? "system"),
                    new NpgsqlParameter("@id", contratoExistente.Id));

                // La fila desapareció entre la lectura y el update (copias divergentes de
                // la base compartida/dedicada): se inserta de nuevo conservando el número
                // de contrato para no desperdiciar el consecutivo.
                if (filas == 0)
                {
                    _context.Contratos.Add(new Contrato
                    {
                        Id = Guid.NewGuid(),
                        TenantId = prestamo.TenantId,
                        PrestamoId = prestamo.Id,
                        NumeroContrato = contratoExistente.NumeroContrato,
                        FechaFirma = DateTime.UtcNow,
                        ContenidoHtml = html,
                        CreatedBy = _currentUser.UserId,
                    });
                    await _context.SaveChangesAsync(cancellationToken);
                }
            }

            return await GetByIdAsync(id, cancellationToken);
        }

        private async Task<string> GenerarContratoHtmlParaRecalculoAsync(SolicitudCredito solicitud, Prestamo prestamo, List<PlanPago> planPagos, CancellationToken cancellationToken)
        {
            return await _contratoHtmlService.GenerarHtmlAsync(prestamo, planPagos, solicitud, cancellationToken);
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
                TipoCuotaId = p.TipoCuotaId,
                MetodoInteres = p.SolicitudCredito?.MetodoInteres,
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
                DiasExcluidosJson = p.DiasExcluidosJson,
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
                        ImagenObjectKey = f.ImagenObjectKey,
                        ImagenUrl = f.ImagenUrl,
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
                UltimosPagos = p.Pagos.OrderByDescending(pg => pg.FechaPago).Select(pg => new PagoDto
                {
                    Id = pg.Id,
                    PrestamoId = pg.PrestamoId,
                    PlanPagoId = pg.PlanPagoId,
                    NumeroCuota = pg.PlanPago?.NumeroCuota,
                    MontoPagado = pg.MontoPagado,
                    MonedaId = pg.MonedaId,
                    MonedaCodigo = pg.Moneda?.Codigo ?? string.Empty,
                    MonedaSimbolo = pg.Moneda?.Simbolo ?? string.Empty,
                    FechaPago = pg.FechaPago,
                    MetodoPagoId = pg.MetodoPagoId,
                    MetodoPagoNombre = pg.MetodoPago?.Nombre ?? string.Empty,
                    NumeroTransaccion = pg.NumeroTransaccion,
                    Banco = pg.Banco,
                    Notas = pg.Notas,
                    UsuarioRegistra = pg.UsuarioRegistra,
                    CreatedAt = pg.CreatedAt,
                    NumeroRecibo = pg.NumeroRecibo,
                    Anulado = pg.Anulado,
                    FechaAnulacion = pg.FechaAnulacion,
                    UsuarioAnula = pg.UsuarioAnula,
                    MotivoAnulacion = pg.MotivoAnulacion,
                }).ToList(),
                CreatedAt = p.CreatedAt,
            };
        }

        /// <summary>
        /// Resuelve método de interés y tipo de tasa desde los parámetros de cálculo
        /// (misma lógica que SolicitudCreditoService, con ParametrosCalculo como base).
        /// </summary>
        private async Task<(int MetodoInteres, int TipoTasa)> ResolverParametrosCalculoAsync(
            decimal tasaInteres, Guid? clasificacionId, CancellationToken cancellationToken)
        {
            var modelo = await _reglaNegocioService.ObtenerValorAsync<string?>(clasificacionId, "Cartera", "ModeloAmortizacion", null, cancellationToken);
            var metodo = await _reglaNegocioService.ObtenerValorAsync<string?>(clasificacionId, "Cartera", "MetodoInteres", null, cancellationToken);
            var tipo = await _reglaNegocioService.ObtenerValorAsync<string?>(clasificacionId, "Cartera", "TipoTasa", null, cancellationToken);

            var tasasTexto = await _reglaNegocioService.ObtenerValorAsync<string?>(clasificacionId, "Solicitud", "TasasDisponibles", null, cancellationToken);
            var tasasDisponibles = ParametrosCalculo.LeerTasas(tasasTexto);
            if (!ParametrosCalculo.EsTasaDisponible(tasaInteres, tasasDisponibles))
                throw new InvalidOperationException($"La tasa {tasaInteres}% no está en la lista de tasas disponibles");

            return ParametrosCalculo.Resolver(modelo, metodo, tipo);
        }

        private static int? ObtenerFrecuenciaPagoDesdeDiasPeriodo(int? diasPeriodo)
        {
            return diasPeriodo switch
            {
                1 => 1,   // Diario
                7 => 2,   // Semanal
                15 => 3,  // Quincenal
                30 => 4,  // Mensual
                _ => null
            };
        }
    }
}
