using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>No-op para proyectos web: la trazabilidad del gestor vive en la app móvil.</summary>
    public class NoOpGestorActividadService : IGestorActividadService
    {
        public Task<Guid> RegistrarAsync(RegistrarActividadGestorRequest request) => Task.FromResult(Guid.Empty);

        public Task<List<ActividadGestorDto>> GetDelDiaAsync() => Task.FromResult(new List<ActividadGestorDto>());

        public Task<ResumenJornadaDto> GetResumenDelDiaAsync() => Task.FromResult(new ResumenJornadaDto());
    }
}
