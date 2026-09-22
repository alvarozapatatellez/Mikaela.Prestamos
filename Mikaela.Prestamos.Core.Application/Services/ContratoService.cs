using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Domain.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class ContratoService : IContratoService
    {
        private readonly PrestamosDbContext _context;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly IFileStorageService _fileStorage;

        public ContratoService(PrestamosDbContext context, IUnitOfWork unitOfWork, ITenantContext tenantContext, IFileStorageService fileStorage)
        {
            _context = context;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _fileStorage = fileStorage;
        }

        public async Task<ContratoDto?> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default)
        {
            var contrato = await _context.Contratos
                .Include(c => c.Firmas)
                .FirstOrDefaultAsync(c => c.PrestamoId == prestamoId, cancellationToken);

            return contrato is null ? null : MapToDto(contrato);
        }

        public async Task<FirmaDigitalDto> AddFirmaAsync(Guid contratoId, AddFirmaRequest request, CancellationToken cancellationToken = default)
        {
            var contrato = await _context.Contratos
                .Include(c => c.Firmas)
                .FirstOrDefaultAsync(c => c.Id == contratoId, cancellationToken)
                ?? throw new InvalidOperationException("Contrato no encontrado");

            var firma = new FirmaDigital
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                ContratoId = contratoId,
                PersonaNombre = request.PersonaNombre,
                Rol = request.Rol,
                ImagenBase64 = string.Empty,
                FechaFirma = DateTime.UtcNow,
            };

            if (!string.IsNullOrWhiteSpace(request.ImagenBase64))
            {
                var imagenResult = await _fileStorage.UploadAsync(
                    "contratos_firmas",
                    firma.Id.ToString(),
                    $"firma_{request.Rol}.png",
                    request.ImagenBase64,
                    "image/png",
                    cancellationToken);
                firma.ImagenObjectKey = imagenResult.ObjectKey;
                firma.ImagenUrl = imagenResult.PublicUrl;
            }

            contrato.Firmas.Add(firma);
            if (contrato.FechaFirma == default)
                contrato.FechaFirma = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new FirmaDigitalDto
            {
                Id = firma.Id,
                ContratoId = firma.ContratoId,
                PersonaNombre = firma.PersonaNombre,
                Rol = firma.Rol,
                ImagenObjectKey = firma.ImagenObjectKey,
                ImagenUrl = firma.ImagenUrl,
                FechaFirma = firma.FechaFirma,
            };
        }

        private static ContratoDto MapToDto(Contrato c)
        {
            return new ContratoDto
            {
                Id = c.Id,
                PrestamoId = c.PrestamoId,
                NumeroContrato = c.NumeroContrato,
                FechaFirma = c.FechaFirma,
                ContenidoHtml = c.ContenidoHtml,
                Firmas = c.Firmas.Select(f => new FirmaDigitalDto
                {
                    Id = f.Id,
                    ContratoId = f.ContratoId,
                    PersonaNombre = f.PersonaNombre,
                    Rol = f.Rol,
                    ImagenObjectKey = f.ImagenObjectKey,
                    ImagenUrl = f.ImagenUrl,
                    FechaFirma = f.FechaFirma,
                }).ToList(),
            };
        }
    }
}
