using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.DTOs;
using Mikaela.Prestamos.Api.Services;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Application.Services;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class RutasVisitaController : ControllerBase
    {
        private readonly IRutaVisitaService _rutaService;
        private readonly ICurrentUserService _currentUser;
        private readonly IGeneradorRutasCobroService _generador;
        private readonly ITenantContext _tenantContext;
        private readonly IZonaHorariaService _zonaHoraria;
        private readonly IVisitaPagoService _visitaPagoService;
        private readonly IRutaEstadisticasService _estadisticasService;
        private readonly ILogger<RutasVisitaController> _logger;
        private readonly PrestamosDbContext _context;

        public RutasVisitaController(
            IRutaVisitaService rutaService,
            ICurrentUserService currentUser,
            IGeneradorRutasCobroService generador,
            ITenantContext tenantContext,
            IZonaHorariaService zonaHoraria,
            IVisitaPagoService visitaPagoService,
            IRutaEstadisticasService estadisticasService,
            ILogger<RutasVisitaController> logger,
            PrestamosDbContext context)
        {
            _rutaService = rutaService;
            _currentUser = currentUser;
            _generador = generador;
            _tenantContext = tenantContext;
            _zonaHoraria = zonaHoraria;
            _visitaPagoService = visitaPagoService;
            _estadisticasService = estadisticasService;
            _logger = logger;
            _context = context;
        }

        [Authorize(Policy = Permissions.Rutas_Read)]
        [HttpGet("gestor/{gestorId}")]
        public async Task<IActionResult> GetByGestor(string gestorId, CancellationToken cancellationToken)
        {
            var rutas = await _rutaService.GetByGestorAsync(gestorId, cancellationToken);
            return Ok(ApiResponse<List<RutaVisitaDto>>.Ok(rutas));
        }

        [Authorize(Policy = Permissions.Rutas_Read)]
        [HttpGet("fecha/{fecha}")]
        public async Task<IActionResult> GetByFecha(DateOnly fecha, CancellationToken cancellationToken)
        {
            var rutas = await _rutaService.GetByFechaAsync(fecha, cancellationToken);
            return Ok(ApiResponse<List<RutaVisitaDto>>.Ok(rutas));
        }

        [Authorize(Policy = Permissions.Rutas_Read)]
        [HttpGet("pendientes-cobro")]
        public async Task<IActionResult> PendientesCobro([FromQuery] DateOnly? fecha, CancellationToken cancellationToken)
        {
            var tenantId = ObtenerTenantId();
            var fechaObjetivo = fecha ?? DateOnly.FromDateTime(await _zonaHoraria.ObtenerHoyLocalAsync(tenantId, cancellationToken));
            var sugerencias = await _generador.ObtenerSugerenciasAsync(tenantId, fechaObjetivo, cancellationToken);
            return Ok(ApiResponse<List<RutaCobroSugeridaDto>>.Ok(sugerencias));
        }

        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost("generar-cobro")]
        public async Task<IActionResult> GenerarCobro([FromBody] GenerarRutasCobroRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var tenantId = ObtenerTenantId();
                var rutas = await _generador.GenerarAsync(tenantId, request.Fecha, _currentUser.UserId, cancellationToken);
                return Ok(ApiResponse<List<RutaVisitaDto>>.Ok(rutas, $"Se generaron {rutas.Count} rutas de cobro"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
            catch (DbUpdateException ex)
            {
                var detalle = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error de integridad al generar rutas de cobro");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    ApiResponse.Failure($"Error de integridad al generar rutas de cobro: {detalle}", HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Read)]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var ruta = await _rutaService.GetByIdAsync(id, cancellationToken);
            if (ruta is null)
                return NotFound(ApiResponse.Failure("Ruta no encontrada", HttpContext.TraceIdentifier));
            return Ok(ApiResponse<RutaVisitaDto>.Ok(ruta));
        }

        [Authorize(Policy = Permissions.Rutas_Read)]
        [HttpGet("visitas/{agendaId:guid}/prestamo")]
        public async Task<IActionResult> GetPrestamoDeVisita(Guid agendaId, CancellationToken cancellationToken)
        {
            try
            {
                var prestamo = await _rutaService.GetPrestamoDeVisitaAsync(agendaId, cancellationToken);
                if (prestamo is null)
                    return NotFound(ApiResponse.Failure("Préstamo no encontrado", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<PrestamoDetalleDto>.Ok(prestamo));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Visitas_ControlTower)]
        [HttpGet("activas")]
        public async Task<IActionResult> GetVisitasActivas(CancellationToken cancellationToken)
        {
            var visitas = await _estadisticasService.GetVisitasActivasAsync(cancellationToken);
            return Ok(ApiResponse<List<VisitaActivaDto>>.Ok(visitas));
        }

        [Authorize(Policy = Permissions.Visitas_ControlTower)]
        [HttpGet("{id:guid}/recorrido")]
        public async Task<IActionResult> GetRecorrido(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var recorrido = await _estadisticasService.GetRecorridoAsync(id, cancellationToken);
                if (recorrido is null)
                    return NotFound(ApiResponse.Failure("Ruta no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse<RecorridoRutaDto>.Ok(recorrido));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
        }

        [Authorize(Policy = Permissions.Visitas_ControlTower)]
        [HttpGet("clientes")]
        public async Task<IActionResult> GetClientesMapa(CancellationToken cancellationToken)
        {
            var clientes = await _estadisticasService.GetClientesMapaAsync(cancellationToken);
            return Ok(ApiResponse<List<ClienteMapaDto>>.Ok(clientes));
        }

        [Authorize(Policy = Permissions.Visitas_ControlTower)]
        [HttpGet("visitas")]
        public async Task<IActionResult> GetVisitasMapa([FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, [FromQuery] string? gestorId, CancellationToken cancellationToken)
        {
            var visitas = await _estadisticasService.GetVisitasMapaAsync(desde, hasta, gestorId, cancellationToken);
            return Ok(ApiResponse<List<VisitaMapaDto>>.Ok(visitas));
        }

        [Authorize(Policy = Permissions.Visitas_ControlTower)]
        [HttpGet("rutas-dia")]
        public async Task<IActionResult> GetRutasDia([FromQuery] DateOnly fecha, [FromQuery] string? gestorId, CancellationToken cancellationToken)
        {
            var rutas = await _estadisticasService.GetRutasPorDiaAsync(fecha, gestorId, cancellationToken);
            return Ok(ApiResponse<List<RutaDiaDto>>.Ok(rutas));
        }

        [Authorize(Policy = Permissions.Visitas_ControlTower)]
        [HttpGet("estadisticas")]
        public async Task<IActionResult> GetEstadisticas(CancellationToken cancellationToken)
        {
            var estadisticas = await _estadisticasService.GetEstadisticasAsync(cancellationToken);
            return Ok(ApiResponse<RutasEstadisticasDto>.Ok(estadisticas));
        }

        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateRutaVisitaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var ruta = await _rutaService.CreateAsync(request, _currentUser.UserId, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = ruta.Id },
                    ApiResponse<RutaVisitaDto>.Ok(ruta, "Ruta creada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpPost("{id:guid}/iniciar")]
        public async Task<IActionResult> IniciarRuta(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var iniciada = await _rutaService.IniciarRutaAsync(id, cancellationToken);
                if (!iniciada)
                    return NotFound(ApiResponse.Failure("Ruta no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Ruta iniciada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpPost("{id:guid}/completar")]
        public async Task<IActionResult> CompletarRuta(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var completada = await _rutaService.CompletarRutaAsync(id, cancellationToken);
                if (!completada)
                    return NotFound(ApiResponse.Failure("Ruta no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Ruta completada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Manage)]
        [HttpPost("{id:guid}/cancelar")]
        public async Task<IActionResult> CancelarRuta(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var cancelada = await _rutaService.CancelarRutaAsync(id, cancellationToken);
                if (!cancelada)
                    return NotFound(ApiResponse.Failure("Ruta no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Ruta cancelada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpPost("visitas/{agendaId:guid}/iniciar")]
        public async Task<IActionResult> IniciarVisita(Guid agendaId, [FromBody] IniciarVisitaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var agenda = await _rutaService.IniciarVisitaAsync(agendaId, request, cancellationToken);
                return Ok(ApiResponse<AgendaGestionDto>.Ok(agenda, "Visita iniciada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpPost("visitas/{agendaId:guid}/completar")]
        public async Task<IActionResult> CompletarVisita(Guid agendaId, [FromBody] CompletarVisitaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var agenda = await _rutaService.CompletarVisitaAsync(agendaId, request, cancellationToken);
                return Ok(ApiResponse<AgendaGestionDto>.Ok(agenda, "Visita completada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpPost("visitas/{agendaId:guid}/registrar-actividad")]
        public async Task<IActionResult> RegistrarActividad(Guid agendaId, [FromBody] RegistrarActividadVisitaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var agenda = await _rutaService.RegistrarActividadAsync(agendaId, request, _currentUser.UserId, cancellationToken);
                return Ok(ApiResponse<AgendaGestionDto>.Ok(agenda, "Actividad registrada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpPost("visitas/{agendaId:guid}/georreferencia")]
        public async Task<IActionResult> RegistrarGeorreferencia(Guid agendaId, [FromBody] GeorreferenciaVisitaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var agenda = await _rutaService.RegistrarGeorreferenciaAsync(agendaId, request, _currentUser.UserId, cancellationToken);
                return Ok(ApiResponse<AgendaGestionDto>.Ok(agenda, "Ubicación del cliente actualizada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpPost("visitas/{agendaId:guid}/desembolso")]
        public async Task<IActionResult> MaterializarDesembolso(Guid agendaId, [FromBody] DesembolsoVisitaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var agenda = await _rutaService.MaterializarDesembolsoAsync(agendaId, request, _currentUser.UserId, cancellationToken);
                return Ok(ApiResponse<AgendaGestionDto>.Ok(agenda, "Desembolso entregado exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpPost("visitas/{agendaId:guid}/solicitud-credito")]
        public async Task<IActionResult> CrearSolicitudCredito(Guid agendaId, [FromBody] SolicitudCreditoVisitaRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var agenda = await _rutaService.CrearSolicitudCreditoAsync(agendaId, request, _currentUser.UserId, cancellationToken);
                return Ok(ApiResponse<AgendaGestionDto>.Ok(agenda, "Solicitud de crédito creada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpPost("visitas/{agendaId:guid}/confirmar")]
        public async Task<IActionResult> ConfirmarVisita(Guid agendaId, CancellationToken cancellationToken)
        {
            try
            {
                var confirmada = await _rutaService.ConfirmarVisitaAsync(agendaId, cancellationToken);
                if (!confirmada)
                    return NotFound(ApiResponse.Failure("Visita no encontrada", HttpContext.TraceIdentifier));
                return Ok(ApiResponse.Ok("Visita confirmada exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }
        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpPost("visitas/{agendaId:guid}/registrar-pago")]
        public async Task<IActionResult> RegistrarPagoVisita(Guid agendaId, [FromBody] CreatePagoRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var resultado = await _visitaPagoService.RegistrarPagoVisitaAsync(agendaId, request, _currentUser.Email ?? _currentUser.UserId, cancellationToken);
                return Ok(ApiResponse<PagoResultDto>.Ok(resultado, "Pago registrado en la visita exitosamente"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        [Authorize(Policy = Permissions.Rutas_Execute)]
        [HttpGet("visitas/{agendaId:guid}/pagos/{pagoId:guid}/recibo")]
        public async Task<IActionResult> GetReciboDeVisita(Guid agendaId, Guid pagoId, CancellationToken cancellationToken)
        {
            try
            {
                var recibo = await _visitaPagoService.GenerarReciboDeVisitaAsync(agendaId, pagoId, cancellationToken);
                return Ok(ApiResponse<ReciboPagoResultDto>.Ok(recibo));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.Failure(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        /// <summary>
        /// Historial de pagos del gestor actual (solo sus clientes), ordenado del mas reciente
        /// al mas antiguo. Es el unico camino de lectura de pagos para un gestor: no tiene
        /// Pagos.Read, asi que la consulta se filtra por el GestorId del prestamo. Solo online:
        /// el historico completo siempre del servidor, nunca de la copia local del dispositivo.
        ///
        /// Cada pago lleva el saldo reconstruido del prestamo antes y despues del pago para
        /// mostrar como se movio el saldo. La corrida se calcula con el historico COMPLETO
        /// del prestamo: una fecha de corte solo oculta pagos de la lista, jamas altera el
        /// saldo de los mostrados. Se reconstruye desde el saldo pendiente actual hacia atras
        /// (saldo inicial ~= saldo actual + total aplicado) porque no hay snapshot historico.
        /// </summary>
        [Authorize(Policy = Permissions.Rutas_Read)]
        [HttpGet("pagos-realizados")]
        public async Task<IActionResult> PagosRealizadosDeGestor([FromQuery] Guid? clienteId, [FromQuery] DateTime? corte, CancellationToken cancellationToken)
        {
            var gestorId = _currentUser.UserId;
            if (string.IsNullOrWhiteSpace(gestorId))
                return Unauthorized(ApiResponse.Failure("Usuario sin identificador", HttpContext.TraceIdentifier));

            var pagos = await _context.Pagos
                .Include(p => p.MetodoPago)
                .Include(p => p.PlanPago)
                .Include(p => p.Distribucion)
                    .ThenInclude(d => d.PlanPago)
                .Include(p => p.Prestamo)
                    .ThenInclude(pr => pr.Cliente)
                .Where(p => p.Prestamo.GestorId == gestorId)
                .ToListAsync(cancellationToken);

            // Saldo pendiente actual por prestamo, para reconstruir la corrida hacia atras.
            var prestamoIds = pagos.Select(p => p.PrestamoId).Distinct().ToList();
            var saldosActuales = await _context.Prestamos
                .AsNoTracking()
                .Where(pr => prestamoIds.Contains(pr.Id))
                .Select(pr => new { pr.Id, pr.SaldoPendiente })
                .ToListAsync(cancellationToken);
            var saldoActualPorPrestamo = saldosActuales.ToDictionary(s => s.Id, s => s.SaldoPendiente);

            var corrida = new Dictionary<Guid, (decimal Antes, decimal Despues)>();
            foreach (var grupo in pagos.GroupBy(p => p.PrestamoId))
            {
                var ordenados = grupo
                    .OrderBy(p => p.FechaPago)
                    .ThenBy(p => p.CreatedAt)
                    .ToList();

                var totalAplicado = ordenados
                    .Where(p => !p.Anulado)
                    .SelectMany(p => p.Distribucion)
                    .Sum(d => d.MontoAplicado);

                saldoActualPorPrestamo.TryGetValue(grupo.Key, out var saldoActual);
                var running = saldoActual + totalAplicado; // saldo inicial reconstruido

                foreach (var p in ordenados)
                {
                    var aplicado = p.Anulado ? 0m : p.Distribucion.Sum(d => d.MontoAplicado);
                    var despues = Math.Max(0m, running - aplicado);
                    corrida[p.Id] = p.Anulado ? (running, running) : (running, despues);
                    if (!p.Anulado)
                        running = despues;
                }
            }

            var dto = pagos
                .Select(p =>
                {
                    corrida.TryGetValue(p.Id, out var saldos);
                    return new PagoHistorialDto
                    {
                        PagoId = p.Id,
                        NumeroRecibo = p.NumeroRecibo,
                        PrestamoId = p.PrestamoId,
                        CodigoPrestamo = p.Prestamo?.Codigo ?? string.Empty,
                        ClienteId = p.Prestamo?.ClienteId ?? Guid.Empty,
                        ClienteNombre = p.Prestamo?.Cliente?.NombreCompleto ?? string.Empty,
                        ClienteDocumento = p.Prestamo?.Cliente?.NumeroDocumento ?? string.Empty,
                        FechaPago = p.FechaPago,
                        MontoPrestamo = p.Prestamo?.MontoAprobado ?? 0m,
                        MontoPagado = p.MontoPagado,
                        MetodoPagoNombre = p.MetodoPago?.Nombre ?? string.Empty,
                        Anulado = p.Anulado,
                        DebidoEnPago = p.Anulado ? 0m : p.Distribucion.Sum(d => d.SaldoRestanteAnterior ?? 0m),
                        MontoAplicadoEnPago = p.Anulado ? 0m : p.Distribucion.Sum(d => d.MontoAplicado),
                        SaldoAntesDelPago = saldos.Antes,
                        SaldoDespuesDelPago = saldos.Despues,
                        Cuotas = p.Distribucion
                            .OrderBy(d => d.NumeroCuota)
                            .Select(d => new PagoCuotaHistorialDto
                            {
                                NumeroCuota = d.NumeroCuota,
                                FechaProgramada = d.PlanPago?.FechaVencimiento
                                    ?? (p.PlanPago is not null && p.PlanPago.NumeroCuota == d.NumeroCuota
                                        ? p.PlanPago.FechaVencimiento
                                        : DateTime.MinValue),
                                MontoCuota = d.PlanPago?.MontoCuota ?? 0,
                                MontoAplicado = d.MontoAplicado,
                                EstadoNuevo = d.EstadoNuevo,
                                SaldoCuotaDespuesDelPago = d.SaldoRestanteAnterior.HasValue
                                    ? Math.Max(0, d.SaldoRestanteAnterior.Value - d.MontoAplicado)
                                    : (d.PlanPago?.SaldoRestante ?? 0),
                            })
                            .ToList(),
                    };
                })
                .Where(x => !clienteId.HasValue || x.ClienteId == clienteId.Value)
                .Where(x => !corte.HasValue || x.FechaPago.Date <= corte.Value.Date)
                .OrderByDescending(x => x.FechaPago)
                .ThenByDescending(x => x.PagoId)
                .ToList();

            return Ok(ApiResponse<List<PagoHistorialDto>>.Ok(dto));
        }

        private Guid ObtenerTenantId()
        {
            var tenantId = _tenantContext.TenantId;
            if (tenantId is null || tenantId == Guid.Empty)
            {
                var claim = _currentUser.TenantId;
                if (Guid.TryParse(claim, out var parsed))
                    tenantId = parsed;
            }
            if (tenantId is null || tenantId == Guid.Empty)
                throw new InvalidOperationException("No se pudo determinar el tenant del usuario.");
            return tenantId.Value;
        }
    }
}
