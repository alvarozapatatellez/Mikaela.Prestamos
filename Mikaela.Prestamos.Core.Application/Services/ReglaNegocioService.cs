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
            await ValidarCategoriaYClaveAsync(tenantId, request.Categoria, request.Clave, cancellationToken);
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

        private async Task ValidarCategoriaYClaveAsync(Guid tenantId, string categoria, string clave, CancellationToken cancellationToken)
        {
            var categoriasParam = await _context.ParametrosGenerales
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == "ReglaNegocio.Categorias", cancellationToken);

            if (categoriasParam is null)
                throw new InvalidOperationException("No existe el parámetro ReglaNegocio.Categorias en el sistema");

            var categorias = System.Text.Json.JsonSerializer.Deserialize<List<string>>(categoriasParam.Valor) ?? new();
            if (!categorias.Contains(categoria))
                throw new InvalidOperationException($"La categoría '{categoria}' no está configurada. Categorías válidas: {string.Join(", ", categorias)}");

            var clavesParam = await _context.ParametrosGenerales
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == $"ReglaNegocio.Claves.{categoria}", cancellationToken);

            if (clavesParam is null)
                throw new InvalidOperationException($"No existe el parámetro ReglaNegocio.Claves.{categoria} en el sistema");

            var claves = System.Text.Json.JsonSerializer.Deserialize<List<string>>(clavesParam.Valor) ?? new();
            if (!claves.Contains(clave))
                throw new InvalidOperationException($"La clave '{clave}' no es válida para la categoría '{categoria}'. Claves válidas: {string.Join(", ", claves)}");
        }
    }
}
