using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class ReglaNegocioService : IReglaNegocioService
    {
        private readonly IReglaNegocioClasificacionRepository _reglaRepo;
        private readonly PrestamosDbContext _context;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;

        public ReglaNegocioService(
            IReglaNegocioClasificacionRepository reglaRepo,
            PrestamosDbContext context,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext)
        {
            _reglaRepo = reglaRepo;
            _context = context;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
        }

        public async Task<T> ObtenerValorAsync<T>(Guid? clasificacionId, string categoria, string clave, T valorDefault, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");
            string? valorTexto = null;

            if (clasificacionId.HasValue)
            {
                var regla = await _reglaRepo.GetByClasificacionCategoriaClaveAsync(
                    tenantId, clasificacionId.Value, categoria, clave, cancellationToken);
                valorTexto = regla?.Valor;
            }

            if (valorTexto is null)
            {
                var parametro = await _context.ParametrosGenerales
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == $"{categoria}.{clave}", cancellationToken);
                valorTexto = parametro?.Valor;
            }

            if (valorTexto is null) return valorDefault;

            try
            {
                return (T)Convert.ChangeType(valorTexto, typeof(T), CultureInfo.InvariantCulture);
            }
            catch
            {
                return valorDefault;
            }
        }

        public async Task<IEnumerable<ReglaNegocioClasificacionDto>> GetByCategoriaAsync(string categoria, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");
            var items = await _context.ReglasNegocioClasificacion
                .AsNoTracking()
                .Include(r => r.Clasificacion)
                .Where(r => r.TenantId == tenantId && r.Categoria == categoria)
                .OrderBy(r => r.Clasificacion.Nombre)
                .ThenBy(r => r.Clave)
                .ToListAsync(cancellationToken);

            return items.Select(MapToDto);
        }

        public async Task<ReglaNegocioClasificacionDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var item = await _context.ReglasNegocioClasificacion
                .AsNoTracking()
                .Include(r => r.Clasificacion)
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

            return item is null ? null : MapToDto(item);
        }

        public async Task<ReglaNegocioClasificacionDto> CreateAsync(CreateReglaNegocioClasificacionRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");
            var regla = new ReglaNegocioClasificacion
            {
                TenantId = tenantId,
                ClasificacionId = request.ClasificacionId,
                Categoria = request.Categoria,
                Clave = request.Clave,
                Valor = request.Valor,
                Descripcion = request.Descripcion,
                CreatedBy = "system",
            };
            await _reglaRepo.AddAsync(regla, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return MapToDto(regla);
        }

        public async Task<ReglaNegocioClasificacionDto?> UpdateAsync(Guid id, UpdateReglaNegocioClasificacionRequest request, CancellationToken cancellationToken = default)
        {
            var regla = await _reglaRepo.GetByIdAsync(id, cancellationToken);
            if (regla is null) return null;

            if (request.Valor is not null) regla.Valor = request.Valor;
            if (request.Descripcion is not null) regla.Descripcion = request.Descripcion;
            regla.UpdatedAt = DateTime.UtcNow;

            _reglaRepo.Update(regla);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return MapToDto(regla);
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var regla = await _reglaRepo.GetByIdAsync(id, cancellationToken);
            if (regla is null) return false;

            _reglaRepo.Delete(regla);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static ReglaNegocioClasificacionDto MapToDto(ReglaNegocioClasificacion r) => new()
        {
            Id = r.Id,
            ClasificacionId = r.ClasificacionId,
            ClasificacionNombre = r.Clasificacion?.Nombre ?? string.Empty,
            Categoria = r.Categoria,
            Clave = r.Clave,
            Valor = r.Valor,
            Descripcion = r.Descripcion,
        };
    }
}
