using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class ContratoTemplateService : IContratoTemplateService
    {
        private readonly IContratoTemplateRepository _repo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;

        public ContratoTemplateService(
            IContratoTemplateRepository repo,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser)
        {
            _repo = repo;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
        }

        public async Task<List<ContratoTemplateDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var items = await _repo.GetAllAsync(cancellationToken);
            return items.Select(MapToDto).OrderBy(t => t.Orden).ToList();
        }

        public async Task<ContratoTemplateDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var item = await _repo.GetByIdAsync(id, cancellationToken);
            return item is null ? null : MapToDto(item);
        }

        public async Task<ContratoTemplateDto> CreateAsync(CreateContratoTemplateRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");

            var entity = new ContratoTemplate
            {
                TenantId = tenantId,
                Nombre = request.Nombre,
                Descripcion = request.Descripcion,
                TipoContrato = request.TipoContrato,
                TipoPlantilla = request.TipoPlantilla,
                ModuloAplicacion = request.ModuloAplicacion,
                ContenidoPlantilla = request.ContenidoPlantilla,
                EstaActiva = request.EstaActiva,
                Orden = request.Orden,
                CreatedBy = _currentUser.UserId,
            };

            await _repo.AddAsync(entity, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(entity);
        }

        public async Task<ContratoTemplateDto?> UpdateAsync(Guid id, UpdateContratoTemplateRequest request, CancellationToken cancellationToken = default)
        {
            var entity = await _repo.GetByIdAsync(id, cancellationToken);
            if (entity is null) return null;

            if (request.Nombre is not null) entity.Nombre = request.Nombre;
            if (request.Descripcion is not null) entity.Descripcion = request.Descripcion;
            if (request.TipoContrato is not null) entity.TipoContrato = request.TipoContrato;
            if (request.TipoPlantilla is not null) entity.TipoPlantilla = request.TipoPlantilla;
            if (request.ModuloAplicacion is not null) entity.ModuloAplicacion = request.ModuloAplicacion;
            if (request.ContenidoPlantilla is not null) entity.ContenidoPlantilla = request.ContenidoPlantilla;
            if (request.EstaActiva.HasValue) entity.EstaActiva = request.EstaActiva.Value;
            if (request.Orden.HasValue) entity.Orden = request.Orden.Value;

            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = _currentUser.UserId;

            _repo.Update(entity);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(entity);
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var entity = await _repo.GetByIdAsync(id, cancellationToken);
            if (entity is null) return false;

            _repo.Delete(entity);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        public string GetDefaultContent(string? tipo = null)
        {
            if (string.Equals(tipo, "Recibo", StringComparison.OrdinalIgnoreCase))
                return Helpers.ReciboHtmlGenerator.DefaultTemplateHtml;

            return Domain.Entities.DefaultContractTemplate.Html;
        }

        private static ContratoTemplateDto MapToDto(ContratoTemplate t)
        {
            return new ContratoTemplateDto
            {
                Id = t.Id,
                Nombre = t.Nombre,
                Descripcion = t.Descripcion,
                TipoContrato = t.TipoContrato,
                TipoPlantilla = t.TipoPlantilla,
                ModuloAplicacion = t.ModuloAplicacion,
                ContenidoPlantilla = t.ContenidoPlantilla,
                EstaActiva = t.EstaActiva,
                Orden = t.Orden,
                CreatedAt = t.CreatedAt,
            };
        }
    }
}