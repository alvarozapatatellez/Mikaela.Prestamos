using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class CierreDiarioService : ICierreDiarioService
    {
        private readonly ICierreDiarioRepository _cierreRepo;
        private readonly IGestorCobranzaRepository _gestorRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;

        public CierreDiarioService(
            ICierreDiarioRepository cierreRepo,
            IGestorCobranzaRepository gestorRepo,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser)
        {
            _cierreRepo = cierreRepo;
            _gestorRepo = gestorRepo;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
        }

        public async Task<CierreDiarioDto> UpsertAsync(UpsertCierreDiarioRequest request, CancellationToken cancellationToken = default)
        {
            var gestorId = string.IsNullOrWhiteSpace(request.GestorId) ? _currentUser.UserId : request.GestorId.Trim();
            if (string.IsNullOrWhiteSpace(gestorId))
                throw new InvalidOperationException("No se pudo determinar el gestor del cierre.");

            var fecha = request.FechaCierre.Date;

            var cierre = await _cierreRepo.GetByGestorYFechaAsync(gestorId, fecha, cancellationToken);
            if (cierre is null)
            {
                cierre = new CierreDiario
                {
                    TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                    GestorId = gestorId,
                    FechaCierre = fecha,
                    CreatedBy = _currentUser.UserId,
                };
                await _cierreRepo.AddAsync(cierre, cancellationToken);
            }
            else
            {
                cierre.UpdatedAt = DateTime.UtcNow;
                cierre.UpdatedBy = _currentUser.UserId;
            }

            cierre.MontoRecaudado = request.MontoRecaudado;
            cierre.MontoPrestado = request.MontoPrestado;
            cierre.Diferencia = request.Diferencia;
            cierre.CantidadCobros = request.CantidadCobros;
            cierre.CantidadGestiones = request.CantidadGestiones;
            cierre.CantidadSolicitudes = request.CantidadSolicitudes;
            cierre.CantidadCaptaciones = request.CantidadCaptaciones;
            cierre.CantidadDesembolsos = request.CantidadDesembolsos;
            cierre.Observaciones = request.Observaciones;
            cierre.Estado = string.IsNullOrWhiteSpace(request.Estado) ? "Abierto" : request.Estado;

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return await MapToDtoAsync(cierre, cancellationToken);
        }

        public async Task<List<CierreDiarioDto>> GetByGestorAsync(string gestorId, DateTime desde, DateTime hasta, CancellationToken cancellationToken = default)
        {
            var cierres = await _cierreRepo.GetByGestorRangoAsync(gestorId, desde.Date, hasta.Date, cancellationToken);
            var nombres = await _gestorRepo.GetNombresByAuthUserIdsAsync(new List<string> { gestorId }, cancellationToken);
            return cierres.Select(c => MapToDto(c, nombres.GetValueOrDefault(c.GestorId) ?? c.GestorId)).ToList();
        }

        public async Task<List<CierreDiarioDto>> GetRangoAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default)
        {
            var cierres = await _cierreRepo.GetRangoAsync(desde.Date, hasta.Date, cancellationToken);
            var gestorIds = cierres.Select(c => c.GestorId).Distinct().ToList();
            var nombres = await _gestorRepo.GetNombresByAuthUserIdsAsync(gestorIds, cancellationToken);
            return cierres.Select(c => MapToDto(c, nombres.GetValueOrDefault(c.GestorId) ?? c.GestorId)).ToList();
        }

        public async Task<List<ResumenCierreMensualDto>> ResumenMensualAsync(int anio, int mes, string? gestorId, CancellationToken cancellationToken = default)
        {
            var desde = new DateTime(anio, mes, 1);
            var hasta = desde.AddMonths(1).AddDays(-1);

            var cierres = await _cierreRepo.GetRangoAsync(desde, hasta, cancellationToken);
            if (!string.IsNullOrWhiteSpace(gestorId))
                cierres = cierres.Where(c => c.GestorId == gestorId.Trim()).ToList();

            var gestorIds = cierres.Select(c => c.GestorId).Distinct().ToList();
            var nombres = await _gestorRepo.GetNombresByAuthUserIdsAsync(gestorIds, cancellationToken);

            return cierres
                .GroupBy(c => c.GestorId)
                .Select(g => new ResumenCierreMensualDto
                {
                    GestorId = g.Key,
                    GestorNombre = nombres.GetValueOrDefault(g.Key) ?? g.Key,
                    Anio = anio,
                    Mes = mes,
                    DiasConCierre = g.Count(),
                    MontoRecaudado = g.Sum(c => c.MontoRecaudado),
                    MontoPrestado = g.Sum(c => c.MontoPrestado),
                    Diferencia = g.Sum(c => c.Diferencia),
                    CantidadCobros = g.Sum(c => c.CantidadCobros),
                    CantidadGestiones = g.Sum(c => c.CantidadGestiones),
                    CantidadSolicitudes = g.Sum(c => c.CantidadSolicitudes),
                    CantidadCaptaciones = g.Sum(c => c.CantidadCaptaciones),
                    CantidadDesembolsos = g.Sum(c => c.CantidadDesembolsos),
                })
                .OrderByDescending(r => r.MontoRecaudado)
                .ToList();
        }

        private async Task<CierreDiarioDto> MapToDtoAsync(CierreDiario c, CancellationToken cancellationToken = default)
        {
            var nombres = await _gestorRepo.GetNombresByAuthUserIdsAsync(new List<string> { c.GestorId }, cancellationToken);
            return MapToDto(c, nombres.GetValueOrDefault(c.GestorId) ?? c.GestorId);
        }

        private static CierreDiarioDto MapToDto(CierreDiario c, string gestorNombre)
        {
            return new CierreDiarioDto
            {
                Id = c.Id,
                GestorId = c.GestorId,
                GestorNombre = gestorNombre,
                FechaCierre = c.FechaCierre,
                MontoRecaudado = c.MontoRecaudado,
                MontoPrestado = c.MontoPrestado,
                Diferencia = c.Diferencia,
                CantidadCobros = c.CantidadCobros,
                CantidadGestiones = c.CantidadGestiones,
                CantidadSolicitudes = c.CantidadSolicitudes,
                CantidadCaptaciones = c.CantidadCaptaciones,
                CantidadDesembolsos = c.CantidadDesembolsos,
                Observaciones = c.Observaciones,
                Estado = c.Estado,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
            };
        }
    }
}
