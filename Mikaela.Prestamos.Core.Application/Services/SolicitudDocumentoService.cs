using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Domain.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class SolicitudDocumentoService : ISolicitudDocumentoService
    {
        private readonly IBaseRepository<SolicitudDocumento> _documentoRepo;
        private readonly IBaseRepository<SolicitudCredito> _solicitudRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;
        private readonly IFileStorageService _fileStorage;

        public SolicitudDocumentoService(
            IBaseRepository<SolicitudDocumento> documentoRepo,
            IBaseRepository<SolicitudCredito> solicitudRepo,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser,
            IFileStorageService fileStorage)
        {
            _documentoRepo = documentoRepo;
            _solicitudRepo = solicitudRepo;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _fileStorage = fileStorage;
        }

        public async Task<List<SolicitudDocumentoDto>> GetBySolicitudAsync(Guid solicitudCreditoId, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var items = await _documentoRepo.GetAllAsync(d =>
                d.TenantId == tenantId &&
                d.SolicitudCreditoId == solicitudCreditoId &&
                d.IsActive, cancellationToken);

            return items.Select(MapToDto).ToList();
        }

        public async Task<SolicitudDocumentoDto> SubirAsync(Guid solicitudCreditoId, SubirSolicitudDocumentoRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");

            var solicitud = await _solicitudRepo.GetByIdAsync(solicitudCreditoId, cancellationToken)
                ?? throw new InvalidOperationException("Solicitud no encontrada");

            ValidarDocumento(request);

            var uploadResult = await _fileStorage.UploadAsync(
                "solicitudes_documentos",
                solicitudCreditoId.ToString(),
                request.NombreArchivo,
                request.Base64Contenido,
                request.ContentType,
                cancellationToken);

            var documento = new SolicitudDocumento
            {
                TenantId = _tenantContext.TenantId!.Value,
                SolicitudCreditoId = solicitudCreditoId,
                Tipo = request.Tipo,
                NombreArchivo = request.NombreArchivo,
                ContentType = request.ContentType,
                Base64Contenido = string.Empty,
                TamanioBytes = uploadResult.ObjectKey != null ? request.Base64Contenido.Length : 0,
                ObjectKey = uploadResult.ObjectKey,
                PublicUrl = uploadResult.PublicUrl,
                CreatedBy = _currentUser.UserId,
            };

            await _documentoRepo.AddAsync(documento, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(documento);
        }

        public async Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var documento = await _documentoRepo.GetAllAsync(d => d.Id == id && d.TenantId == tenantId, cancellationToken);
            var entity = documento.FirstOrDefault();
            if (entity is null) return false;

            if (!string.IsNullOrWhiteSpace(entity.ObjectKey))
            {
                await _fileStorage.DeleteAsync(entity.ObjectKey, cancellationToken);
            }

            entity.IsActive = false;
            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = _currentUser.UserId;
            _documentoRepo.Update(entity);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static void ValidarDocumento(SubirSolicitudDocumentoRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Tipo))
                throw new InvalidOperationException("El tipo de documento es requerido");

            if (string.IsNullOrWhiteSpace(request.Base64Contenido))
                throw new InvalidOperationException("El contenido del documento es requerido");

            if (!request.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Solo se permiten imágenes");

            var tamanio = CalcularTamanio(request.Base64Contenido);
            const long maxBytes = 2 * 1024 * 1024; // 2 MB
            if (tamanio > maxBytes)
                throw new InvalidOperationException($"El archivo excede el tamaño máximo permitido de 2 MB");
        }

        private static long CalcularTamanio(string base64)
        {
            var padding = base64.EndsWith("==") ? 2 : base64.EndsWith("=") ? 1 : 0;
            return (base64.Length * 3 / 4) - padding;
        }

        private static SolicitudDocumentoDto MapToDto(SolicitudDocumento d)
        {
            return new SolicitudDocumentoDto
            {
                Id = d.Id,
                SolicitudCreditoId = d.SolicitudCreditoId,
                Tipo = d.Tipo,
                NombreArchivo = d.NombreArchivo,
                ContentType = d.ContentType,
                ObjectKey = d.ObjectKey,
                PublicUrl = d.PublicUrl,
                TamanioBytes = d.TamanioBytes,
                CreatedAt = d.CreatedAt,
            };
        }
    }
}
