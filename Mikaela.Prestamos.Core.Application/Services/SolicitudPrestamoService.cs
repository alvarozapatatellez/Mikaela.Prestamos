using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class SolicitudPrestamoService : ISolicitudPrestamoService
    {
        private readonly ISolicitudPrestamoRepository _solicitudRepo;
        private readonly IPrestamoRepository _prestamoRepo;
        private readonly IClienteRepository _clienteRepo;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;
        private readonly ITenantContext _tenantContext;

        public SolicitudPrestamoService(
            ISolicitudPrestamoRepository solicitudRepo,
            IPrestamoRepository prestamoRepo,
            IClienteRepository clienteRepo,
            ICatalogoLookup catalogoLookup,
            IUnitOfWork unitOfWork,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo,
            ITenantContext tenantContext)
        {
            _solicitudRepo = solicitudRepo;
            _prestamoRepo = prestamoRepo;
            _clienteRepo = clienteRepo;
            _catalogoLookup = catalogoLookup;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
            _tenantContext = tenantContext;
        }

        public async Task<List<SolicitudPrestamoDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
            var solicitudes = _currentUser.Permissions.Contains("Solicitudes.ReadAll")
                ? await _solicitudRepo.GetAllWithDetailsAsync(cancellationToken)
                : await _solicitudRepo.GetAllWithDetailsAsync(s => s.GestorId == _currentUser.UserId || (s.GestorId != null && ids.Contains(s.GestorId)), cancellationToken);
            return solicitudes.Select(MapToDto).ToList();
        }

        public async Task<SolicitudPrestamoDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            return solicitud is null ? null : MapToDto(solicitud);
        }

        public async Task<SolicitudPrestamoDto> CreateAsync(CreateSolicitudRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var cliente = await _clienteRepo.GetByIdAsync(request.ClienteId, cancellationToken)
                ?? throw new InvalidOperationException("Cliente no encontrado");

            var estadoBorrador = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("Borrador", cancellationToken);

            var solicitud = new SolicitudPrestamo
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                ClienteId = request.ClienteId,
                TipoPrestamoId = request.TipoPrestamoId,
                MontoSolicitado = request.MontoSolicitado,
                PlazoMeses = request.PlazoMeses,
                TasaInteres = request.TasaInteres,
                Descripcion = request.Descripcion,
                MonedaId = request.MonedaId,
                EstadoId = estadoBorrador.Id,
                Ubicacion = request.Latitud.ToPoint(request.Longitud),
                GestorId = _currentUser.UserId,
                CreatedBy = userId,
            };

            await _solicitudRepo.AddAsync(solicitud, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(solicitud);
        }

        public async Task<SolicitudPrestamoDto?> UpdateAsync(Guid id, UpdateSolicitudRequest request, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return null;

            if (solicitud.Estado.Nombre != "Borrador")
                throw new InvalidOperationException("Solo se puede editar solicitudes en estado Borrador");

            if (request.TipoPrestamoId.HasValue)
                solicitud.TipoPrestamoId = request.TipoPrestamoId.Value;
            if (request.MontoSolicitado.HasValue)
                solicitud.MontoSolicitado = request.MontoSolicitado.Value;
            if (request.PlazoMeses.HasValue)
                solicitud.PlazoMeses = request.PlazoMeses.Value;
            if (request.TasaInteres.HasValue)
                solicitud.TasaInteres = request.TasaInteres.Value;
            if (request.Descripcion is not null)
                solicitud.Descripcion = request.Descripcion;
            if (request.Latitud.HasValue || request.Longitud.HasValue)
                solicitud.Ubicacion = request.Latitud.ToPoint(request.Longitud);

            solicitud.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(solicitud);
        }

        public async Task<bool> SubmitAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return false;

            if (solicitud.Estado.Nombre != "Borrador")
                throw new InvalidOperationException("Solo se puede enviar a revisión solicitudes en estado Borrador");

            var estadoRevision = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("EnRevisión", cancellationToken);
            solicitud.EstadoId = estadoRevision.Id;
            solicitud.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<PrestamoResultDto?> ApproveAsync(Guid id, AprobarSolicitudRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return null;

            if (solicitud.Estado.Nombre != "EnRevisión")
                throw new InvalidOperationException("Solo se puede aprobar solicitudes en estado EnRevisión");

            using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var estadoAprobado = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("Aprobado", cancellationToken);
                solicitud.EstadoId = estadoAprobado.Id;
                solicitud.UpdatedAt = DateTime.UtcNow;

                var estadoActivo = await _catalogoLookup.GetByNameAsync<EstadoPrestamo>("Activo", cancellationToken);
                var estadoPendiente = await _catalogoLookup.GetByNameAsync<EstadoCuota>("Pendiente", cancellationToken);

                var fechaVencimiento = request.FechaDesembolso.AddMonths(request.PlazoMeses);

                var prestamo = new Prestamo
                {
                    TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                    SolicitudId = solicitud.Id,
                    ClienteId = solicitud.ClienteId,
                    TipoPrestamoId = solicitud.TipoPrestamoId,
                    MontoAprobado = request.MontoAprobado,
                    TasaInteres = request.TasaInteres,
                    PlazoMeses = request.PlazoMeses,
                    FechaDesembolso = request.FechaDesembolso,
                    FechaVencimiento = fechaVencimiento,
                    SaldoPendiente = request.MontoAprobado,
                    SaldoCapital = request.MontoAprobado,
                    MonedaId = request.MonedaId,
                    EstadoId = estadoActivo.Id,
                    GestorId = solicitud.GestorId,
                    CreatedBy = userId,
                };

                await _prestamoRepo.AddAsync(prestamo, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var planPagos = CalcularAmortizacion(
                    _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                    prestamo.Id,
                    request.MontoAprobado,
                    request.TasaInteres,
                    request.PlazoMeses,
                    request.FechaDesembolso,
                    estadoPendiente.Id);

                foreach (var plan in planPagos)
                {
                    prestamo.PlanPagos.Add(plan);
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                prestamo.SaldoCapital = planPagos.Sum(c => c.Capital);
                prestamo.SaldoPendiente = planPagos.Sum(c => c.MontoCuota);
                prestamo.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                if (!string.IsNullOrEmpty(request.NumeroContrato))
                {
                    prestamo.Contrato = new Contrato
                    {
                        TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                        PrestamoId = prestamo.Id,
                        NumeroContrato = request.NumeroContrato,
                        CreatedBy = userId,
                    };
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                }

                await _unitOfWork.CommitAsync(transaction, cancellationToken);

                prestamo = await _prestamoRepo.GetWithPlanPagosAsync(prestamo.Id, cancellationToken);
                return MapToPrestamoResult(prestamo!);
            }
            catch
            {
                await _unitOfWork.RollbackAsync(transaction, cancellationToken);
                throw;
            }
        }

        public async Task<bool> RejectAsync(Guid id, string? motivo, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return false;

            if (solicitud.Estado.Nombre != "EnRevisión")
                throw new InvalidOperationException("Solo se puede rechazar solicitudes en estado EnRevisión");

            var estadoRechazado = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("Rechazado", cancellationToken);
            solicitud.EstadoId = estadoRechazado.Id;
            solicitud.Descripcion = motivo;
            solicitud.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return false;

            if (solicitud.Estado.Nombre is "Aprobado" or "Cancelado")
                throw new InvalidOperationException("No se puede cancelar una solicitud aprobada o ya cancelada");

            var estadoCancelado = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("Cancelado", cancellationToken);
            solicitud.EstadoId = estadoCancelado.Id;
            solicitud.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<SolicitudPrestamoDto?> AssignGestorAsync(Guid id, string gestorId, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return null;

            solicitud.GestorId = gestorId;
            solicitud.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(solicitud);
        }

        internal static List<PlanPago> CalcularAmortizacion(
            Guid tenantId,
            Guid prestamoId,
            decimal monto,
            decimal tasaInteresAnual,
            int plazoMeses,
            DateTime fechaDesembolso,
            Guid estadoPendienteId)
        {
            var cuotas = new List<PlanPago>();
            var tasaMensual = tasaInteresAnual / 100m / 12m;
            var saldo = monto;

            var factor = (decimal)Math.Pow((double)(1 + tasaMensual), plazoMeses);
            var cuotaFija = monto * tasaMensual * factor / (factor - 1);

            for (int i = 1; i <= plazoMeses; i++)
            {
                var interes = saldo * tasaMensual;
                var capital = cuotaFija - interes;
                saldo -= capital;

                cuotas.Add(new PlanPago
                {
                    TenantId = tenantId,
                    PrestamoId = prestamoId,
                    NumeroCuota = i,
                    FechaVencimiento = fechaDesembolso.AddMonths(i),
                    MontoCuota = Math.Round(cuotaFija, 2),
                    Capital = Math.Round(capital, 2),
                    Interes = Math.Round(interes, 2),
                    SaldoRestante = Math.Round(saldo < 0 ? 0 : saldo, 2),
                    EstadoCuotaId = estadoPendienteId,
                });
            }

            AmortizacionHelper.AjustarUltimaCuota(cuotas, monto);
            return cuotas;
        }

        private static SolicitudPrestamoDto MapToDto(SolicitudPrestamo s)
        {
            return new SolicitudPrestamoDto
            {
                Id = s.Id,
                ClienteId = s.ClienteId,
                ClienteNombre = s.Cliente?.NombreCompleto ?? string.Empty,
                ClienteDocumento = s.Cliente?.NumeroDocumento ?? string.Empty,
                TipoPrestamoId = s.TipoPrestamoId,
                TipoPrestamoNombre = s.TipoPrestamo?.Nombre ?? string.Empty,
                MontoSolicitado = s.MontoSolicitado,
                PlazoMeses = s.PlazoMeses,
                TasaInteres = s.TasaInteres,
                Descripcion = s.Descripcion,
                EstadoId = s.EstadoId,
                EstadoNombre = s.Estado?.Nombre ?? string.Empty,
                MonedaId = s.MonedaId,
                MonedaCodigo = s.Moneda?.Codigo ?? string.Empty,
                MonedaSimbolo = s.Moneda?.Simbolo ?? string.Empty,
                Latitud = s.Ubicacion.GetLatitud(),
                Longitud = s.Ubicacion.GetLongitud(),
                GestorId = s.GestorId,
                CreatedAt = s.CreatedAt,
            };
        }

        private static PrestamoResultDto MapToPrestamoResult(Prestamo p)
        {
            return new PrestamoResultDto
            {
                Id = p.Id,
                SolicitudId = p.SolicitudId ?? Guid.Empty,
                ClienteId = p.ClienteId,
                ClienteNombre = p.Cliente?.NombreCompleto ?? string.Empty,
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
            };
        }
    }
}
