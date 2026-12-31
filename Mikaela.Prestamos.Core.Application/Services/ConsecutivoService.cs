using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class ConsecutivoService : IConsecutivoService
    {
        private readonly IConsecutivoRepository _repo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly PrestamosDbContext _context;

        public ConsecutivoService(
            IConsecutivoRepository repo,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            PrestamosDbContext context)
        {
            _repo = repo;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _context = context;
        }

        public async Task<string> GenerarSiguienteAsync(string codigo, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");
            var consecutivo = await _repo.GetByCodigoAsync(tenantId, codigo, cancellationToken);

            if (consecutivo is null)
                throw new InvalidOperationException($"No existe el consecutivo con código '{codigo}' para este tenant. Configurelo en Administración > Consecutivos.");

            consecutivo.ValorActual++;
            _repo.Update(consecutivo);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Formatear(consecutivo, consecutivo.ValorActual);
        }

        public async Task<string> GenerarSiguienteParaEntidadAsync(string entidad, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");
            var clave = $"Consecutivo.{entidad}";

            // 1. Override explícito mediante Parámetro General (casos avanzados).
            var parametro = await _context.ParametrosGenerales
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == clave, cancellationToken);

            if (parametro is not null)
                return await GenerarSiguienteAsync(parametro.Valor, cancellationToken);

            // 2. Resolución por Entidad asignada al consecutivo (modo estándar).
            var consecutivo = await _context.Consecutivos
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Entidad == entidad, cancellationToken);

            if (consecutivo is null)
                throw new InvalidOperationException($"No hay un consecutivo configurado para la entidad '{entidad}'. Cree un consecutivo con Entidad='{entidad}' o defina el parámetro general '{clave}'.");

            return await GenerarSiguienteAsync(consecutivo.Codigo, cancellationToken);
        }

        public async Task<List<string>> GenerarSiguientesParaEntidadAsync(string entidad, int cantidad, CancellationToken cancellationToken = default)
        {
            if (cantidad <= 0)
                return [];

            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");
            var clave = $"Consecutivo.{entidad}";

            // Override explícito mediante Parámetro General (casos avanzados).
            var parametro = await _context.ParametrosGenerales
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == clave, cancellationToken);

            if (parametro is not null)
                return await GenerarSiguientesAsync(parametro.Valor, cantidad, cancellationToken);

            var consecutivo = await _context.Consecutivos
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Entidad == entidad, cancellationToken)
                ?? throw new InvalidOperationException($"No hay un consecutivo configurado para la entidad '{entidad}'. Cree un consecutivo con Entidad='{entidad}' o defina el parámetro general '{clave}'.");

            return await GenerarSiguientesAsync(consecutivo.Codigo, cantidad, cancellationToken);
        }

        /// <summary>
        /// Asigna `cantidad` números en una única lectura y un único update del consecutivo.
        /// </summary>
        public async Task<List<string>> GenerarSiguientesAsync(string codigo, int cantidad, CancellationToken cancellationToken = default)
        {
            if (cantidad <= 0)
                return [];

            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");
            var consecutivo = await _repo.GetByCodigoAsync(tenantId, codigo, cancellationToken)
                ?? throw new InvalidOperationException($"No existe el consecutivo con código '{codigo}' para este tenant. Configurelo en Administración > Consecutivos.");

            var valorInicial = consecutivo.ValorActual + 1;
            consecutivo.ValorActual += cantidad;
            _repo.Update(consecutivo);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var numeros = new List<string>(cantidad);
            for (var valor = valorInicial; valor < valorInicial + cantidad; valor++)
                numeros.Add(Formatear(consecutivo, valor));
            return numeros;
        }

        public async Task<IEnumerable<ConsecutivoDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var items = await _repo.GetAllAsync(cancellationToken);
            return items.Select(MapToDto);
        }

        public async Task<ConsecutivoDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var item = await _repo.GetByIdAsync(id, cancellationToken);
            return item is null ? null : MapToDto(item);
        }

        public async Task<ConsecutivoDto> CreateAsync(CreateConsecutivoRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");
            var consecutivo = new Consecutivo
            {
                TenantId = tenantId,
                Codigo = request.Codigo,
                Entidad = request.Entidad,
                Prefijo = request.Prefijo,
                Sufijo = request.Sufijo,
                Longitud = request.Longitud,
                ValorActual = request.ValorActual,
                CreatedBy = "system",
            };
            await _repo.AddAsync(consecutivo, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return MapToDto(consecutivo);
        }

        public async Task<ConsecutivoDto?> UpdateAsync(Guid id, UpdateConsecutivoRequest request, CancellationToken cancellationToken = default)
        {
            var consecutivo = await _repo.GetByIdAsync(id, cancellationToken);
            if (consecutivo is null) return null;

            if (request.Entidad is not null) consecutivo.Entidad = request.Entidad;
            if (request.Prefijo is not null) consecutivo.Prefijo = request.Prefijo;
            if (request.Sufijo is not null) consecutivo.Sufijo = request.Sufijo;
            if (request.Longitud.HasValue) consecutivo.Longitud = request.Longitud.Value;
            if (request.ValorActual.HasValue) consecutivo.ValorActual = request.ValorActual.Value;
            consecutivo.UpdatedAt = DateTime.UtcNow;

            _repo.Update(consecutivo);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return MapToDto(consecutivo);
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var consecutivo = await _repo.GetByIdAsync(id, cancellationToken);
            if (consecutivo is null) return false;

            _repo.Delete(consecutivo);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static string Formatear(Consecutivo c, int valor) =>
            $"{c.Prefijo ?? ""}{valor.ToString($"D{c.Longitud}")}{c.Sufijo ?? ""}";

        private ConsecutivoDto MapToDto(Consecutivo c)
        {
            var entidadNombre = string.IsNullOrEmpty(c.Entidad)
                ? null
                : _context.EntidadesConsecutivo
                    .AsNoTracking()
                    .FirstOrDefault(e => e.Codigo == c.Entidad)?.Nombre;

            return new ConsecutivoDto
            {
                Id = c.Id,
                Codigo = c.Codigo,
                Entidad = c.Entidad,
                EntidadNombre = entidadNombre,
                Prefijo = c.Prefijo,
                Sufijo = c.Sufijo,
                Longitud = c.Longitud,
                ValorActual = c.ValorActual,
                SiguienteValor = Formatear(c, c.ValorActual + 1),
            };
        }
    }
}
