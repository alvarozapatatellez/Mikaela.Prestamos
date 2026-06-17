using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class GestionCobranzaService : IGestionCobranzaService
    {
        private readonly IGestionCobranzaRepository _gestionRepo;
        private readonly IRegistroGestionRepository _registroRepo;
        private readonly IPrestamoRepository _prestamoRepo;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IUnitOfWork _unitOfWork;

        public GestionCobranzaService(
            IGestionCobranzaRepository gestionRepo,
            IRegistroGestionRepository registroRepo,
            IPrestamoRepository prestamoRepo,
            ICatalogoLookup catalogoLookup,
            IUnitOfWork unitOfWork)
        {
            _gestionRepo = gestionRepo;
            _registroRepo = registroRepo;
            _prestamoRepo = prestamoRepo;
            _catalogoLookup = catalogoLookup;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<GestionCobranzaDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var gestiones = await _gestionRepo.GetAllAsync(cancellationToken);
            return gestiones.Select(MapToDto).ToList();
        }

        public async Task<GestionCobranzaDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var gestion = await _gestionRepo.GetWithDetailsAsync(id, cancellationToken);
            return gestion is null ? null : MapToDto(gestion);
        }

        public async Task<List<GestionCobranzaDto>> GetByGestorAsync(string gestorId, CancellationToken cancellationToken = default)
        {
            var gestiones = await _gestionRepo.GetByGestorAsync(gestorId, cancellationToken);
            return gestiones.Select(MapToDto).ToList();
        }

        public async Task<List<GestionCobranzaDto>> GetByPrestamoAsync(Guid prestamoId, CancellationToken cancellationToken = default)
        {
            var gestiones = await _gestionRepo.GetByPrestamoAsync(prestamoId, cancellationToken);
            return gestiones.Select(MapToDto).ToList();
        }

        public async Task<GestionCobranzaDto> CreateAsync(CreateGestionCobranzaRequest request, CancellationToken cancellationToken = default)
        {
            var prestamo = await _prestamoRepo.GetByIdAsync(request.PrestamoId, cancellationToken)
                ?? throw new InvalidOperationException("Préstamo no encontrado");

            var estadoAlDia = await _catalogoLookup.GetByNameAsync<EstadoGestionCobranza>("AlDía", cancellationToken);

            var gestion = new GestionCobranza
            {
                PrestamoId = request.PrestamoId,
                GestorId = request.GestorId,
                GestorCobranzaId = request.GestorCobranzaId,
                EstadoId = estadoAlDia.Id,
                FechaAsignacion = DateTime.UtcNow,
                Notas = request.Notas,
            };

            await _gestionRepo.AddAsync(gestion, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(gestion);
        }

        public async Task<GestionCobranzaDto?> AsignarGestorAsync(Guid id, AsignarGestorRequest request, CancellationToken cancellationToken = default)
        {
            var gestion = await _gestionRepo.GetWithDetailsAsync(id, cancellationToken);
            if (gestion is null) return null;

            gestion.GestorId = request.GestorId;
            gestion.GestorCobranzaId = request.GestorCobranzaId;
            gestion.FechaAsignacion = DateTime.UtcNow;
            gestion.UpdatedAt = DateTime.UtcNow;

            _gestionRepo.Update(gestion);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(gestion);
        }

        public async Task<List<RegistroGestionDto>> GetRegistrosAsync(Guid gestionId, CancellationToken cancellationToken = default)
        {
            var registros = await _registroRepo.GetByGestionCobranzaAsync(gestionId, cancellationToken);
            return registros.Select(MapToRegistroDto).ToList();
        }

        private static GestionCobranzaDto MapToDto(GestionCobranza g)
        {
            return new GestionCobranzaDto
            {
                Id = g.Id,
                PrestamoId = g.PrestamoId,
                ClienteNombre = g.Prestamo?.Cliente?.NombreCompleto ?? string.Empty,
                GestorId = g.GestorId,
                GestorNombre = g.GestorNombre ?? g.GestorId,
                GestorCobranzaId = g.GestorCobranzaId,
                EstadoId = g.EstadoId,
                EstadoNombre = g.Estado?.Nombre ?? string.Empty,
                FechaAsignacion = g.FechaAsignacion,
                Notas = g.Notas,
                CreatedAt = g.CreatedAt,
            };
        }

        private static RegistroGestionDto MapToRegistroDto(RegistroGestion r)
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
