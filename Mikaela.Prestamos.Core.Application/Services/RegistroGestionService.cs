using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class RegistroGestionService : IRegistroGestionService
    {
        private readonly IRegistroGestionRepository _registroRepo;
        private readonly IGestionCobranzaRepository _gestionRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;

        public RegistroGestionService(
            IRegistroGestionRepository registroRepo,
            IGestionCobranzaRepository gestionRepo,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext)
        {
            _registroRepo = registroRepo;
            _gestionRepo = gestionRepo;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
        }

        public async Task<RegistroGestionDto> CreateAsync(CreateRegistroGestionRequest request, CancellationToken cancellationToken = default)
        {
            var gestion = await _gestionRepo.GetByIdAsync(request.GestionCobranzaId, cancellationToken)
                ?? throw new InvalidOperationException("Gestión de cobranza no encontrada");

            var registro = new RegistroGestion
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                GestionCobranzaId = request.GestionCobranzaId,
                TipoGestionId = request.TipoGestionId,
                FechaGestion = request.FechaGestion,
                Resultado = request.Resultado,
                Notas = request.Notas,
                PersonaContacto = request.PersonaContacto,
                FirmaBase64 = request.FirmaBase64,
                EvidenciaFotografica = request.EvidenciaFotografica,
                Ubicacion = request.Latitud.ToPoint(request.Longitud),
            };

            await _registroRepo.AddAsync(registro, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(registro);
        }

        public async Task<List<RegistroGestionDto>> GetByGestionCobranzaAsync(Guid gestionCobranzaId, CancellationToken cancellationToken = default)
        {
            var registros = await _registroRepo.GetByGestionCobranzaAsync(gestionCobranzaId, cancellationToken);
            return registros.Select(MapToDto).ToList();
        }

        private static RegistroGestionDto MapToDto(RegistroGestion r)
        {
            return new RegistroGestionDto
            {
                Id = r.Id,
                GestionCobranzaId = r.GestionCobranzaId,
                TipoGestionId = r.TipoGestionId,
                TipoGestionNombre = r.TipoGestion?.Nombre ?? string.Empty,
                FechaGestion = r.FechaGestion,
                Resultado = r.Resultado,
                Notas = r.Notas,
                PersonaContacto = r.PersonaContacto,
                FirmaBase64 = r.FirmaBase64,
                EvidenciaFotografica = r.EvidenciaFotografica,
                Latitud = r.Ubicacion.GetLatitud(),
                Longitud = r.Ubicacion.GetLongitud(),
                CreatedAt = r.CreatedAt,
            };
        }
    }
}
