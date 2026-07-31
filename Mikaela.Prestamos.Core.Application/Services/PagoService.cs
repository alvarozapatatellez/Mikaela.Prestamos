using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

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

        public PagoService(
            IPagoRepository pagoRepo,
            IPrestamoRepository prestamoRepo,
            ICatalogoLookup catalogoLookup,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo)
        {
            _pagoRepo = pagoRepo;
            _prestamoRepo = prestamoRepo;
            _catalogoLookup = catalogoLookup;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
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

            using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var pago = new Pago
                {
                    TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                    PrestamoId = request.PrestamoId,
                    MontoPagado = request.MontoPagado,
                    MonedaId = request.MonedaId,
                    FechaPago = request.FechaPago.ToUniversalTime(),
                    MetodoPagoId = request.MetodoPagoId,
                    NumeroTransaccion = request.NumeroTransaccion,
                    Banco = request.Banco,
                    EvidenciaUrl = request.EvidenciaUrl,
                    Notas = request.Notas,
                    UsuarioRegistra = usuario,
                };

                var montoRestante = request.MontoPagado;
                var cuotasImpactadas = new List<CuotaImpactadaDto>();
                var estadoPagada = await _catalogoLookup.GetByNameAsync<EstadoCuota>("Pagada", cancellationToken);
                var estadoVencida = await _catalogoLookup.GetByNameAsync<EstadoCuota>("Vencida", cancellationToken);

                foreach (var cuota in cuotasPendientes)
                {
                    if (montoRestante <= 0) break;

                    var estadoAnterior = cuota.EstadoCuota.Nombre;
                    var debeActual = cuota.EstadoCuota.Nombre == "Parcial"
                        ? cuota.SaldoRestante ?? cuota.MontoCuota
                        : cuota.MontoCuota;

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
                    }
                    else
                    {
                        var nuevoSaldo = debeActual - montoRestante;
                        cuota.SaldoRestante = nuevoSaldo;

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
                        montoRestante = 0;
                        break;
                    }
                }

                await _pagoRepo.AddAsync(pago, cancellationToken);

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
                EvidenciaUrl = pago.EvidenciaUrl,
                Notas = pago.Notas,
                UsuarioRegistra = pago.UsuarioRegistra,
                CreatedAt = pago.CreatedAt,
            };
        }
    }
}
