using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Domain.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;
using Microsoft.EntityFrameworkCore;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class PagoService : IPagoService
    {
        private readonly IPagoRepository _pagoRepo;
        private readonly IPrestamoRepository _prestamoRepo;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;
        private readonly IContratoTemplateRepository _contratoTemplateRepo;
        private readonly IConsecutivoService _consecutivoService;
        private readonly INotificacionService _notificacionService;
        private readonly IReglaNegocioService _reglaNegocioService;
        private readonly IFileStorageService _fileStorage;
        private readonly PrestamosDbContext _context;

        public PagoService(
            IPagoRepository pagoRepo,
            IPrestamoRepository prestamoRepo,
            ICatalogoLookup catalogoLookup,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo,
            IContratoTemplateRepository contratoTemplateRepo,
            IConsecutivoService consecutivoService,
            INotificacionService notificacionService,
            IReglaNegocioService reglaNegocioService,
            IFileStorageService fileStorage,
            PrestamosDbContext context)
        {
            _pagoRepo = pagoRepo;
            _prestamoRepo = prestamoRepo;
            _catalogoLookup = catalogoLookup;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
            _contratoTemplateRepo = contratoTemplateRepo;
            _consecutivoService = consecutivoService;
            _notificacionService = notificacionService;
            _reglaNegocioService = reglaNegocioService;
            _fileStorage = fileStorage;
            _context = context;
        }

        public async Task<PagoResultDto> RegistrarPagoAsync(CreatePagoRequest request, string usuario, CancellationToken cancellationToken = default)
        {
            var prestamo = await _prestamoRepo.GetWithPlanPagosAsync(request.PrestamoId, cancellationToken)
                ?? throw new InvalidOperationException("Préstamo no encontrado");

            if (prestamo.Estado.Nombre is "Pagado" or "Castigado")
                throw new InvalidOperationException($"No se pueden registrar pagos en un préstamo en estado {prestamo.Estado.Nombre}");

            if (request.MontoPagado <= 0)
                throw new InvalidOperationException("El monto del pago debe ser mayor a cero");

            var cuotasPendientes = prestamo.PlanPagos
                .Where(c => c.EstadoCuota.Nombre is "Pendiente" or "Vencida" or "Parcial")
                .OrderBy(c => c.NumeroCuota)
                .ToList();

            if (cuotasPendientes.Count == 0)
                throw new InvalidOperationException("El préstamo no tiene cuotas pendientes");

            var saldoPendienteAntes = cuotasPendientes.Sum(c =>
                c.EstadoCuota.Nombre == "Parcial" ? (c.SaldoRestante ?? c.MontoCuota) : c.MontoCuota);

            if (request.MontoPagado > saldoPendienteAntes)
                throw new InvalidOperationException($"El monto pagado (C$ {request.MontoPagado:N2}) excede el saldo pendiente C$ {saldoPendienteAntes:N2}");

            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");

            using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var numeroRecibo = await _consecutivoService.GenerarSiguienteParaEntidadAsync("Recibo", cancellationToken);

                var pago = new Pago
                {
                    TenantId = tenantId,
                    PrestamoId = request.PrestamoId,
                    MontoPagado = request.MontoPagado,
                    MonedaId = request.MonedaId,
                    // El dispositivo envía la fecha del pago en hora local (reloj de pared).
                    // No convertir a UTC: cualquier conversión por zona horaria puede correr
                    // la fecha a "ayer" (hay un corte de día a las 6:00 am del gestor).
                    FechaPago = DateTime.SpecifyKind(request.FechaPago, DateTimeKind.Utc),
                    MetodoPagoId = request.MetodoPagoId,
                    NumeroTransaccion = request.NumeroTransaccion,
                    Banco = request.Banco,
                    EvidenciaUrl = null,
                    Notas = request.Notas,
                    UsuarioRegistra = usuario,
                    NumeroRecibo = numeroRecibo,
                    AgendaGestionId = request.AgendaGestionId,
                };

                // Subir evidencia de pago a Garage si viene en Base64
                if (!string.IsNullOrWhiteSpace(request.EvidenciaBase64))
                {
                    var evidenciaResult = await _fileStorage.UploadAsync(
                        "pagos",
                        pago.Id.ToString(),
                        "evidencia.jpg",
                        request.EvidenciaBase64,
                        "image/jpeg",
                        cancellationToken);
                    pago.EvidenciaObjectKey = evidenciaResult.ObjectKey;
                    pago.EvidenciaUrl = evidenciaResult.PublicUrl;
                }
                else if (!string.IsNullOrWhiteSpace(request.EvidenciaUrl))
                {
                    // Retrocompatibilidad: si el cliente ya envía una URL, se conserva
                    pago.EvidenciaUrl = request.EvidenciaUrl;
                }

                var montoRestante = request.MontoPagado;
                var cuotasImpactadas = new List<CuotaImpactadaDto>();
                var estadoPagada = await _catalogoLookup.GetByNameAsync<EstadoCuota>("Pagada", cancellationToken);

                foreach (var cuota in cuotasPendientes)
                {
                    if (montoRestante <= 0) break;

                    var estadoAnterior = cuota.EstadoCuota.Nombre;
                    var debeActual = cuota.EstadoCuota.Nombre == "Parcial"
                        ? cuota.SaldoRestante ?? cuota.MontoCuota
                        : cuota.MontoCuota;
                    var saldoAnterior = cuota.SaldoRestante;
                    var montoAplicado = Math.Min(montoRestante, debeActual);

                    if (montoRestante >= debeActual)
                    {
                        montoRestante -= debeActual;
                        cuota.EstadoCuotaId = estadoPagada.Id;
                        cuota.SaldoRestante = 0;
                        pago.PlanPagoId = cuota.Id;

                        cuotasImpactadas.Add(new CuotaImpactadaDto
                        {
                            PlanPagoId = cuota.Id,
                            NumeroCuota = cuota.NumeroCuota,
                            EstadoAnterior = estadoAnterior,
                            EstadoNuevo = "Pagada",
                        });

                        pago.Distribucion.Add(new PagoCuota
                        {
                            TenantId = tenantId,
                            PagoId = pago.Id,
                            PlanPagoId = cuota.Id,
                            NumeroCuota = cuota.NumeroCuota,
                            MontoAplicado = montoAplicado,
                            EstadoAnterior = estadoAnterior,
                            EstadoNuevo = "Pagada",
                            SaldoRestanteAnterior = saldoAnterior,
                        });
                    }
                    else
                    {
                        montoRestante = 0;
                        cuota.SaldoRestante = debeActual - montoAplicado;

                        if (cuota.EstadoCuota.Nombre != "Parcial")
                        {
                            var estadoParcial = await _catalogoLookup.GetByNameAsync<EstadoCuota>("Parcial", cancellationToken);
                            cuota.EstadoCuotaId = estadoParcial.Id;
                        }

                        pago.PlanPagoId = cuota.Id;
                        cuotasImpactadas.Add(new CuotaImpactadaDto
                        {
                            PlanPagoId = cuota.Id,
                            NumeroCuota = cuota.NumeroCuota,
                            EstadoAnterior = estadoAnterior,
                            EstadoNuevo = "Parcial",
                        });

                        pago.Distribucion.Add(new PagoCuota
                        {
                            TenantId = tenantId,
                            PagoId = pago.Id,
                            PlanPagoId = cuota.Id,
                            NumeroCuota = cuota.NumeroCuota,
                            MontoAplicado = montoAplicado,
                            EstadoAnterior = estadoAnterior,
                            EstadoNuevo = "Parcial",
                            SaldoRestanteAnterior = saldoAnterior,
                        });
                    }
                }

                await _pagoRepo.AddAsync(pago, cancellationToken);

                _unitOfWork.DetectChanges();

                prestamo.SaldoCapital = prestamo.PlanPagos
                    .Where(c => c.EstadoCuota.Nombre != "Pagada")
                    .Sum(c => c.Capital);

                prestamo.SaldoPendiente = prestamo.PlanPagos
                    .Where(c => c.EstadoCuota.Nombre != "Pagada")
                    .Sum(c => c.EstadoCuota.Nombre == "Parcial"
                        ? (c.SaldoRestante ?? c.MontoCuota)
                        : c.MontoCuota);

                var tieneVencidas = prestamo.PlanPagos.Any(c => c.EstadoCuota.Nombre == "Vencida");
                var todasPagadas = prestamo.PlanPagos.All(c => c.EstadoCuota.Nombre == "Pagada");

                if (todasPagadas)
                {
                    var estadoPagado = await _catalogoLookup.GetByNameAsync<EstadoPrestamo>("Pagado", cancellationToken);
                    prestamo.EstadoId = estadoPagado.Id;
                    prestamo.SaldoPendiente = 0;
                    prestamo.SaldoCapital = 0;
                }
                else if (tieneVencidas)
                {
                    var estadoMora = await _catalogoLookup.GetByNameAsync<EstadoPrestamo>("Mora", cancellationToken);
                    prestamo.EstadoId = estadoMora.Id;
                }
                else
                {
                    var estadoActivo = await _catalogoLookup.GetByNameAsync<EstadoPrestamo>("Activo", cancellationToken);
                    prestamo.EstadoId = estadoActivo.Id;
                }

                if (prestamo.GestionCobranza is not null)
                {
                    var estadoGestionNombre = tieneVencidas ? "EnMora" : "AlDía";
                    var estadoGestion = await _catalogoLookup.GetByNameAsync<EstadoGestionCobranza>(estadoGestionNombre, cancellationToken);
                    prestamo.GestionCobranza.EstadoId = estadoGestion.Id;
                    prestamo.GestionCobranza.UpdatedAt = DateTime.UtcNow;
                    prestamo.GestionCobranza.UpdatedBy = usuario;
                }

                prestamo.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitAsync(transaction, cancellationToken);

                if (!string.IsNullOrEmpty(prestamo.GestorId))
                {
                    await _notificacionService.CrearAsync(
                        tenantId,
                        prestamo.GestorId,
                        "PagoRegistrado",
                        $"Pago recibido - {prestamo.Codigo}",
                        $"Se registró un pago de {prestamo.Moneda?.Simbolo ?? "C$"} {request.MontoPagado:N2} para el préstamo {prestamo.Codigo}.",
                        prestamo.Id.ToString(),
                        cancellationToken);
                }

                if (todasPagadas && !string.IsNullOrEmpty(prestamo.GestorId))
                {
                    await _notificacionService.CrearAsync(
                        tenantId,
                        prestamo.GestorId,
                        "PrestamoPagado",
                        $"Préstamo saldado - {prestamo.Codigo}",
                        $"El préstamo {prestamo.Codigo} del cliente {prestamo.Cliente?.NombreCompleto ?? "N/A"} ha sido pagado completamente.",
                        prestamo.Id.ToString(),
                        cancellationToken);
                }

                return new PagoResultDto
                {
                    Pago = MapToDto(pago),
                    NuevoSaldoPendiente = prestamo.SaldoPendiente,
                    NuevoSaldoCapital = prestamo.SaldoCapital,
                    CuotasImpactadas = cuotasImpactadas,
                };
            }
            catch
            {
                await _unitOfWork.RollbackAsync(transaction, cancellationToken);
                throw;
            }
        }

        public async Task<PagoResultDto?> CerrarPrestamoAnteriorAsync(Guid prestamoNuevoId, string usuario, CancellationToken cancellationToken = default)
        {
            if (prestamoNuevoId == Guid.Empty) return null;

            var prestamoNuevo = await _prestamoRepo.GetByIdAsync(prestamoNuevoId, cancellationToken);
            if (prestamoNuevo is null
                || prestamoNuevo.PrestamoAnteriorId is null
                || prestamoNuevo.PrestamoAnteriorId == Guid.Empty) return null;

            var prestamoAnterior = await _prestamoRepo.GetWithPlanPagosAsync(prestamoNuevo.PrestamoAnteriorId.Value, cancellationToken);
            if (prestamoAnterior is null) return null;

            if (prestamoAnterior.Estado?.Nombre is "Pagado" or "Castigado") return null;

            var cuotasPendientes = prestamoAnterior.PlanPagos
                .Where(c => c.EstadoCuota.Nombre is "Pendiente" or "Vencida" or "Parcial")
                .ToList();

            if (cuotasPendientes.Count == 0) return null;

            var montoPendiente = cuotasPendientes.Sum(c =>
                c.EstadoCuota.Nombre == "Parcial" ? (c.SaldoRestante ?? c.MontoCuota) : c.MontoCuota);

            if (montoPendiente <= 0) return null;

            var cierreAnterior = await _reglaNegocioService.ObtenerValorAsync(
                prestamoAnterior.Cliente?.ClasificacionId,
                "Renovacion",
                "CierreAnterior",
                "SinCierre",
                cancellationToken);

            if (!string.Equals(cierreAnterior, "PagoEnDesembolso", StringComparison.OrdinalIgnoreCase)) return null;

            MetodoPago metodoRefinanciamiento;
            try
            {
                metodoRefinanciamiento = await _catalogoLookup.GetByNameAsync<MetodoPago>("Refinanciamiento", cancellationToken);
            }
            catch (InvalidOperationException)
            {
                throw new InvalidOperationException("No existe el método de pago 'Refinanciamiento' en el catálogo. Verifique el seeding del tenant (MetodosPago).");
            }

            return await RegistrarPagoAsync(new CreatePagoRequest
            {
                PrestamoId = prestamoAnterior.Id,
                MontoPagado = montoPendiente,
                MonedaId = prestamoAnterior.MonedaId,
                FechaPago = DateTime.UtcNow,
                MetodoPagoId = metodoRefinanciamiento.Id,
                Notas = "Liquidación automática del préstamo anterior por refinanciamiento (Renovacion.CierreAnterior = PagoEnDesembolso)",
            }, usuario, cancellationToken);
        }

        public async Task<AnularPagoResultDto> AnularPagoAsync(Guid id, AnularPagoRequest request, string usuario, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Motivo))
                throw new InvalidOperationException("Debe indicar el motivo de la anulación");

            var pago = await _pagoRepo.GetForAnulacionAsync(id, cancellationToken)
                ?? throw new InvalidOperationException("Pago no encontrado");

            if (pago.Anulado)
                throw new InvalidOperationException("El pago ya fue anulado");

            var prestamo = pago.Prestamo;
            if (prestamo.Estado.Nombre == "Castigado")
                throw new InvalidOperationException("No se puede anular un pago en un préstamo castigado");

            using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var estadosRestaurados = new Dictionary<Guid, string>();
                var cuotasReversadas = new List<CuotaImpactadaDto>();

                if (pago.Distribucion.Count > 0)
                {
                    foreach (var detalle in pago.Distribucion.OrderByDescending(d => d.NumeroCuota).ToList())
                    {
                        var cuota = prestamo.PlanPagos.FirstOrDefault(c => c.Id == detalle.PlanPagoId);
                        if (cuota is null) continue;

                        var estadoRestaurado = await _catalogoLookup.GetByNameAsync<EstadoCuota>(detalle.EstadoAnterior, cancellationToken);
                        cuota.EstadoCuotaId = estadoRestaurado.Id;
                        cuota.SaldoRestante = detalle.SaldoRestanteAnterior;
                        estadosRestaurados[cuota.Id] = detalle.EstadoAnterior;

                        cuotasReversadas.Add(new CuotaImpactadaDto
                        {
                            PlanPagoId = cuota.Id,
                            NumeroCuota = cuota.NumeroCuota,
                            EstadoAnterior = detalle.EstadoNuevo,
                            EstadoNuevo = detalle.EstadoAnterior,
                        });
                    }
                }
                else
                {
                    var cuotasOrdenadas = prestamo.PlanPagos.OrderBy(c => c.NumeroCuota).ToList();
                    var ultimaCuota = pago.PlanPago?.NumeroCuota
                        ?? cuotasOrdenadas.FirstOrDefault(c => c.Id == pago.PlanPagoId)?.NumeroCuota;
                    var montoRestante = pago.MontoPagado;
                    var estadoPendiente = await _catalogoLookup.GetByNameAsync<EstadoCuota>("Pendiente", cancellationToken);

                    foreach (var cuota in cuotasOrdenadas.Where(c => ultimaCuota is null || c.NumeroCuota <= ultimaCuota).Reverse())
                    {
                        if (montoRestante <= 0.01m) break;
                        var estadoNombre = cuota.EstadoCuota?.Nombre;
                        if (estadoNombre is not ("Pagada" or "Parcial")) continue;

                        var montoAplicado = estadoNombre == "Parcial"
                            ? cuota.MontoCuota - (cuota.SaldoRestante ?? cuota.MontoCuota)
                            : cuota.MontoCuota;
                        if (montoAplicado <= 0) continue;

                        montoRestante -= montoAplicado;
                        cuota.EstadoCuotaId = estadoPendiente.Id;
                        cuota.SaldoRestante = cuota.MontoCuota;
                        estadosRestaurados[cuota.Id] = "Pendiente";

                        cuotasReversadas.Add(new CuotaImpactadaDto
                        {
                            PlanPagoId = cuota.Id,
                            NumeroCuota = cuota.NumeroCuota,
                            EstadoAnterior = estadoNombre,
                            EstadoNuevo = "Pendiente",
                        });
                    }

                    if (montoRestante > 0.01m)
                        throw new InvalidOperationException(
                            $"No se pudo revertir el pago: su distribución de cuotas no está registrada y el monto C$ {pago.MontoPagado:N2} no coincide con las cuotas afectadas. Contacte al administrador.");
                }

                string EstadoCuotaNombre(PlanPago cuota) =>
                    estadosRestaurados.TryGetValue(cuota.Id, out var nombre) ? nombre : (cuota.EstadoCuota?.Nombre ?? string.Empty);

                prestamo.SaldoCapital = prestamo.PlanPagos
                    .Where(c => EstadoCuotaNombre(c) != "Pagada")
                    .Sum(c => c.Capital);

                prestamo.SaldoPendiente = prestamo.PlanPagos
                    .Where(c => EstadoCuotaNombre(c) != "Pagada")
                    .Sum(c => EstadoCuotaNombre(c) == "Parcial"
                        ? (c.SaldoRestante ?? c.MontoCuota)
                        : c.MontoCuota);

                var tieneVencidas = prestamo.PlanPagos.Any(c => EstadoCuotaNombre(c) == "Vencida");
                var todasPagadas = prestamo.PlanPagos.All(c => EstadoCuotaNombre(c) == "Pagada");

                if (todasPagadas)
                {
                    var estadoPagado = await _catalogoLookup.GetByNameAsync<EstadoPrestamo>("Pagado", cancellationToken);
                    prestamo.EstadoId = estadoPagado.Id;
                    prestamo.SaldoPendiente = 0;
                    prestamo.SaldoCapital = 0;
                }
                else if (tieneVencidas)
                {
                    var estadoMora = await _catalogoLookup.GetByNameAsync<EstadoPrestamo>("Mora", cancellationToken);
                    prestamo.EstadoId = estadoMora.Id;
                }
                else
                {
                    var estadoActivo = await _catalogoLookup.GetByNameAsync<EstadoPrestamo>("Activo", cancellationToken);
                    prestamo.EstadoId = estadoActivo.Id;
                }

                if (prestamo.GestionCobranza is not null)
                {
                    var estadoGestionNombre = tieneVencidas ? "EnMora" : "AlDía";
                    var estadoGestion = await _catalogoLookup.GetByNameAsync<EstadoGestionCobranza>(estadoGestionNombre, cancellationToken);
                    prestamo.GestionCobranza.EstadoId = estadoGestion.Id;
                    prestamo.GestionCobranza.UpdatedAt = DateTime.UtcNow;
                    prestamo.GestionCobranza.UpdatedBy = usuario;
                }

                pago.Anulado = true;
                pago.FechaAnulacion = DateTime.UtcNow;
                pago.UsuarioAnula = usuario;
                pago.MotivoAnulacion = request.Motivo;

                prestamo.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitAsync(transaction, cancellationToken);

                return new AnularPagoResultDto
                {
                    Pago = MapToDto(pago),
                    NuevoSaldoPendiente = prestamo.SaldoPendiente,
                    NuevoSaldoCapital = prestamo.SaldoCapital,
                    CuotasReversadas = cuotasReversadas,
                };
            }
            catch
            {
                await _unitOfWork.RollbackAsync(transaction, cancellationToken);
                throw;
            }
        }

        public async Task<ReciboPagoResultDto> GenerarReciboHtmlAsync(Guid pagoId, CancellationToken cancellationToken = default)
        {
            var pago = await _pagoRepo.GetForReciboAsync(pagoId, cancellationToken)
                ?? throw new InvalidOperationException("Pago no encontrado");

            var (empresaNombre, empresaTelefono) = await ObtenerDatosEmpresaReciboAsync(cancellationToken);

            var modelo = new ReciboPagoModeloDto
            {
                EmpresaNombre = empresaNombre,
                EmpresaSlogan = empresaTelefono,
                NumeroRecibo = pago.NumeroRecibo,
                NumeroContrato = pago.Prestamo?.Contrato?.NumeroContrato ?? string.Empty,
                CodigoPrestamo = pago.Prestamo?.Codigo ?? string.Empty,
                TipoPrestamoNombre = pago.Prestamo?.TipoPrestamo?.Nombre ?? string.Empty,
                ClienteNombre = pago.Prestamo?.Cliente?.NombreCompleto ?? string.Empty,
                ClienteCedula = pago.Prestamo?.Cliente?.NumeroDocumento ?? string.Empty,
                ClienteDireccion = pago.Prestamo?.Cliente?.Direccion ?? string.Empty,
                MonedaSimbolo = pago.Moneda?.Simbolo ?? "C$",
                MontoPagado = pago.MontoPagado,
                FechaPago = pago.FechaPago,
                FechaEmision = DateTime.UtcNow,
                MetodoPagoNombre = pago.MetodoPago?.Nombre ?? string.Empty,
                NumeroTransaccion = pago.NumeroTransaccion,
                Banco = pago.Banco,
                Notas = pago.Notas,
                UsuarioRegistra = pago.UsuarioRegistra,
                NumeroCuota = pago.PlanPago?.NumeroCuota,
                MontoCuota = pago.PlanPago?.MontoCuota ?? 0,
                CapitalCuota = pago.PlanPago?.Capital ?? 0,
                InteresCuota = pago.PlanPago?.Interes ?? 0,
                CuotaEstado = pago.PlanPago?.EstadoCuota?.Nombre,
                SaldoPendiente = pago.Prestamo?.SaldoPendiente ?? 0,
                EsAnulado = pago.Anulado,
                MotivoAnulacion = pago.MotivoAnulacion,
                FechaAnulacion = pago.FechaAnulacion,
                UsuarioAnula = pago.UsuarioAnula,
                Distribucion = pago.Distribucion
                    .OrderBy(d => d.NumeroCuota)
                    .Select(d => new ReciboPagoItemDto
                    {
                        NumeroCuota = d.NumeroCuota,
                        MontoAplicado = d.MontoAplicado,
                        EstadoAnterior = d.EstadoAnterior,
                        EstadoNuevo = d.EstadoNuevo,
                    }).ToList(),
            };

            var template = await _contratoTemplateRepo.GetActivaByTipoAsync("Recibo", cancellationToken);

            var html = template is not null
                ? ReciboHtmlGenerator.RenderizarPlantilla(template.ContenidoPlantilla, modelo)
                : ReciboHtmlGenerator.Generar(modelo);

            return new ReciboPagoResultDto
            {
                NumeroRecibo = pago.NumeroRecibo,
                Titulo = $"Recibo {pago.NumeroRecibo}",
                ContenidoHtml = html,
            };
        }

        public async Task<List<PagoDto>> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default)
        {
            var prestamo = await _prestamoRepo.GetByIdAsync(prestamoId, cancellationToken);
            if (prestamo is null) return [];

            if (!_currentUser.Permissions.Contains("Pagos.ReadAll"))
            {
                var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
                if (prestamo.GestorId != _currentUser.UserId && (prestamo.GestorId == null || !ids.Contains(prestamo.GestorId)))
                    return [];
            }

            var pagos = await _pagoRepo.GetByPrestamoAsync(prestamoId, cancellationToken);
            return pagos.Select(MapToDto).ToList();
        }

        public async Task<PagoDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var pago = await _pagoRepo.GetWithDetailsAsync(id, cancellationToken);
            return pago is null ? null : MapToDto(pago);
        }

        private async Task<(string nombre, string telefono)> ObtenerDatosEmpresaReciboAsync(CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.TenantId;
            string nombre = string.Empty;
            string telefono = string.Empty;

            if (tenantId.HasValue)
            {
                var parametros = await _context.ParametrosGenerales
                    .AsNoTracking()
                    .Where(p => p.TenantId == tenantId &&
                                (p.Clave == "ReciboTicket.EmpresaNombre" || p.Clave == "ReciboTicket.EmpresaTelefono"))
                    .ToListAsync(cancellationToken);

                nombre = parametros.FirstOrDefault(p => p.Clave == "ReciboTicket.EmpresaNombre")?.Valor ?? string.Empty;
                telefono = parametros.FirstOrDefault(p => p.Clave == "ReciboTicket.EmpresaTelefono")?.Valor ?? string.Empty;
            }

            return (nombre, telefono);
        }

        private static PagoDto MapToDto(Pago pago)
        {
            return new PagoDto
            {
                Id = pago.Id,
                PrestamoId = pago.PrestamoId,
                PlanPagoId = pago.PlanPagoId,
                NumeroCuota = pago.PlanPago?.NumeroCuota,
                MontoPagado = pago.MontoPagado,
                MonedaId = pago.MonedaId,
                MonedaCodigo = pago.Moneda?.Codigo ?? string.Empty,
                MonedaSimbolo = pago.Moneda?.Simbolo ?? string.Empty,
                FechaPago = pago.FechaPago,
                MetodoPagoId = pago.MetodoPagoId,
                MetodoPagoNombre = pago.MetodoPago?.Nombre ?? string.Empty,
                NumeroTransaccion = pago.NumeroTransaccion,
                Banco = pago.Banco,
                EvidenciaObjectKey = pago.EvidenciaObjectKey,
                EvidenciaUrl = pago.EvidenciaUrl,
                Notas = pago.Notas,
                UsuarioRegistra = pago.UsuarioRegistra,
                CreatedAt = pago.CreatedAt,
                NumeroRecibo = pago.NumeroRecibo,
                Anulado = pago.Anulado,
                FechaAnulacion = pago.FechaAnulacion,
                UsuarioAnula = pago.UsuarioAnula,
                MotivoAnulacion = pago.MotivoAnulacion,
            };
        }
    }
}
