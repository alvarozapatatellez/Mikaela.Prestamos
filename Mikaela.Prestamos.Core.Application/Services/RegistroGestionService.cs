using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class RegistroGestionService : IRegistroGestionService
    {
        private readonly IRegistroGestionRepository _registroRepo;
        private readonly IGestionCobranzaRepository _gestionRepo;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;
        private readonly IPagoService _pagoService;

        public RegistroGestionService(
            IRegistroGestionRepository registroRepo,
            IGestionCobranzaRepository gestionRepo,
            ICatalogoLookup catalogoLookup,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser,
            IPagoService pagoService)
        {
            _registroRepo = registroRepo;
            _gestionRepo = gestionRepo;
            _catalogoLookup = catalogoLookup;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _pagoService = pagoService;
        }

        public async Task<RegistroGestionDto> CreateAsync(CreateRegistroGestionRequest request, CancellationToken cancellationToken = default)
        {
            GestionCobranza? gestion = null;
            if (request.GestionCobranzaId.HasValue)
            {
                gestion = await _gestionRepo.GetWithDetailsAsync(request.GestionCobranzaId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Gestión de cobranza no encontrada");
            }

            var tipoGestion = await ResolverTipoGestionAsync(request, cancellationToken);

            var registro = new RegistroGestion
            {
                TenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                GestionCobranzaId = request.GestionCobranzaId,
                GestionClienteId = request.GestionClienteId,
                AgendaGestionId = request.AgendaGestionId,
                TipoGestionId = tipoGestion.Id,
                FechaGestion = request.FechaGestion.Kind == DateTimeKind.Local ? request.FechaGestion.ToUniversalTime() : request.FechaGestion,
                FechaInicio = request.FechaInicio,
                Resultado = request.Resultado,
                Notas = request.Notas,
                PersonaContacto = request.PersonaContacto,
                FirmaBase64 = request.FirmaBase64,
                EvidenciaFotografica = request.EvidenciaFotografica,
                Ubicacion = request.Latitud.ToPoint(request.Longitud),
                CreatedBy = _currentUser.UserId,
            };

            await _registroRepo.AddAsync(registro, cancellationToken);

            if (gestion is not null
                && tipoGestion.Nombre == "Desembolso"
                && gestion.Estado?.Nombre == "PendienteDesembolso"
                && request.Resultado != "Pendiente")
            {
                var estadoAlDia = await _catalogoLookup.GetByNameAsync<EstadoGestionCobranza>("AlDía", cancellationToken);
                gestion.EstadoId = estadoAlDia.Id;
                gestion.UpdatedAt = DateTime.UtcNow;
                gestion.UpdatedBy = _currentUser.UserId;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (gestion is not null
                && tipoGestion.Nombre == "Desembolso"
                && gestion.Prestamo is not null)
            {
                await _pagoService.CerrarPrestamoAnteriorAsync(gestion.Prestamo.Id, _currentUser.UserId, cancellationToken);
            }

            return MapToDto(registro);
        }

        private async Task<TipoGestion> ResolverTipoGestionAsync(CreateRegistroGestionRequest request, CancellationToken cancellationToken)
        {
            if (request.TipoGestionId != Guid.Empty)
            {
                return await _catalogoLookup.GetByIdAsync<TipoGestion>(request.TipoGestionId, cancellationToken)
                    ?? throw new InvalidOperationException("Tipo de gestión no encontrado");
            }

            if (!string.IsNullOrWhiteSpace(request.TipoGestionNombre))
            {
                return await _catalogoLookup.GetByNameAsync<TipoGestion>(request.TipoGestionNombre, cancellationToken);
            }

            throw new InvalidOperationException("Debe indicarse el tipo de gestión de la actividad");
        }

        public async Task<List<RegistroGestionDto>> GetByGestorAsync(string gestorId, DateTime desde, DateTime hasta, CancellationToken cancellationToken = default)
        {
            var registros = await _registroRepo.GetByGestorAsync(gestorId, desde, hasta, cancellationToken);
            return registros.Select(MapToDto).ToList();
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
                GestionClienteId = r.GestionClienteId,
                TipoGestionId = r.TipoGestionId,
                TipoGestionNombre = r.TipoGestion?.Nombre ?? string.Empty,
                FechaGestion = r.FechaGestion,
                FechaInicio = r.FechaInicio,
                DuracionMinutos = r.FechaInicio.HasValue
                    ? Math.Round((r.FechaGestion - r.FechaInicio.Value).TotalMinutes, 1)
                    : null,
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
