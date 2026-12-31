using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>Creación online de solicitudes desde la web (admin/supervisor).</summary>
    public class WebSolicitudGestorService : ISolicitudGestorService
    {
        private readonly ISolicitudCreditoService _solicitudApi;

        public WebSolicitudGestorService(ISolicitudCreditoService solicitudApi)
        {
            _solicitudApi = solicitudApi;
        }

        public async Task<SolicitudGestorResult> CrearAsync(CreateSolicitudCreditoRequest request)
        {
            var creada = await _solicitudApi.CreateAsync(request);
            if (creada is null)
                throw new InvalidOperationException("No se pudo crear la solicitud");

            return new SolicitudGestorResult
            {
                Id = creada.Id,
                CodigoSolicitud = creada.CodigoSolicitud,
                EsOffline = false,
            };
        }

        public Task<List<SolicitudCreditoLocalResumenDto>> ObtenerLocalesAsync()
            => Task.FromResult(new List<SolicitudCreditoLocalResumenDto>());

        public Task<SolicitudCreditoLocalDetalleDto?> ObtenerLocalPorIdAsync(Guid id)
            => Task.FromResult<SolicitudCreditoLocalDetalleDto?>(null);

        public Task<bool> ActualizarLocalAsync(Guid id, CreateSolicitudCreditoRequest request)
            => Task.FromResult(false);

        public Task<string> ExportarLocalesAsync()
            => Task.FromResult("La exportación de backup solo está disponible en la app móvil.");

        public Task<int> ImportarLocalesAsync()
            => Task.FromResult(0);
    }
}
