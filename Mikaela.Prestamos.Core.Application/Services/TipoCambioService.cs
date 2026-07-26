using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface ITipoCambioService
    {
        Task<List<TipoCambioDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<TipoCambioDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<TipoCambioDto> CreateAsync(CreateTipoCambioRequest request, string userId, CancellationToken cancellationToken = default);
        Task<TipoCambioDto?> UpdateAsync(Guid id, UpdateTipoCambioRequest request, string userId, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, string userId, CancellationToken cancellationToken = default);
        Task<ConversionResultDto> ConvertAsync(ConversionRequest request, CancellationToken cancellationToken = default);
    }

    public class TipoCambioService : ITipoCambioService
    {
        private readonly PrestamosDbContext _context;
        private readonly ITipoCambioProviderFactory _providerFactory;
        private readonly ITenantContext _tenantContext;

        public TipoCambioService(
            PrestamosDbContext context,
            ITipoCambioProviderFactory providerFactory,
            ITenantContext tenantContext)
        {
            _context = context;
            _providerFactory = providerFactory;
            _tenantContext = tenantContext;
        }

        public async Task<List<TipoCambioDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.TiposCambio
                .Include(t => t.MonedaOrigen)
                .Include(t => t.MonedaDestino)
                .OrderByDescending(t => t.FechaInicio)
                .Select(t => MapToDto(t))
                .ToListAsync(cancellationToken);
        }

        public async Task<TipoCambioDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tipo = await _context.TiposCambio
                .Include(t => t.MonedaOrigen)
                .Include(t => t.MonedaDestino)
                .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
            return tipo is null ? null : MapToDto(tipo);
        }

        public async Task<TipoCambioDto> CreateAsync(CreateTipoCambioRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var entity = new TipoCambio
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                MonedaOrigenId = request.MonedaOrigenId,
                MonedaDestinoId = request.MonedaDestinoId,
                Tasa = request.Tasa,
                FechaInicio = request.FechaInicio,
                FechaFin = request.FechaFin,
                CreatedBy = userId,
            };

            _context.TiposCambio.Add(entity);
            await _context.SaveChangesAsync(cancellationToken);

            await _context.Entry(entity).Reference(t => t.MonedaOrigen).LoadAsync(cancellationToken);
            await _context.Entry(entity).Reference(t => t.MonedaDestino).LoadAsync(cancellationToken);

            return MapToDto(entity);
        }

        public async Task<TipoCambioDto?> UpdateAsync(Guid id, UpdateTipoCambioRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var entity = await _context.TiposCambio.FindAsync([id], cancellationToken);
            if (entity is null) return null;

            entity.Tasa = request.Tasa;
            entity.FechaInicio = request.FechaInicio;
            entity.FechaFin = request.FechaFin;
            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = userId;

            await _context.SaveChangesAsync(cancellationToken);

            await _context.Entry(entity).Reference(t => t.MonedaOrigen).LoadAsync(cancellationToken);
            await _context.Entry(entity).Reference(t => t.MonedaDestino).LoadAsync(cancellationToken);

            return MapToDto(entity);
        }

        public async Task<bool> DeleteAsync(Guid id, string userId, CancellationToken cancellationToken = default)
        {
            var entity = await _context.TiposCambio.FindAsync([id], cancellationToken);
            if (entity is null) return false;

            entity.IsActive = false;
            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = userId;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<ConversionResultDto> ConvertAsync(ConversionRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no identificado");

            var provider = await _providerFactory.GetProviderAsync(tenantId);
            var result = await provider.GetTasaAsync(request.MonedaOrigenId, request.MonedaDestinoId, tenantId);

            var monedaOrigen = await _context.Monedas.FindAsync([request.MonedaOrigenId], cancellationToken);
            var monedaDestino = await _context.Monedas.FindAsync([request.MonedaDestinoId], cancellationToken);

            return new ConversionResultDto
            {
                MonedaOrigenId = request.MonedaOrigenId,
                MonedaOrigenCodigo = monedaOrigen?.Codigo ?? string.Empty,
                MonedaDestinoId = request.MonedaDestinoId,
                MonedaDestinoCodigo = monedaDestino?.Codigo ?? string.Empty,
                Tasa = result.Tasa,
                MontoOriginal = request.Monto,
                MontoConvertido = Math.Round(request.Monto * result.Tasa, 2),
                Fuente = result.Fuente,
            };
        }

        private static TipoCambioDto MapToDto(TipoCambio t)
        {
            return new TipoCambioDto
            {
                Id = t.Id,
                MonedaOrigenId = t.MonedaOrigenId,
                MonedaOrigenCodigo = t.MonedaOrigen?.Codigo ?? string.Empty,
                MonedaOrigenNombre = t.MonedaOrigen?.Nombre ?? string.Empty,
                MonedaDestinoId = t.MonedaDestinoId,
                MonedaDestinoCodigo = t.MonedaDestino?.Codigo ?? string.Empty,
                MonedaDestinoNombre = t.MonedaDestino?.Nombre ?? string.Empty,
                Tasa = t.Tasa,
                FechaInicio = t.FechaInicio,
                FechaFin = t.FechaFin,
            };
        }
    }
}
