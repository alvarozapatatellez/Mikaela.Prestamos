using NetTopologySuite.Geometries;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public record GeocercaResult(bool DentroGeocerca, double DistanciaMetros, double RadioConfiguradoMts);

    public interface IGeocercaService
    {
        Task<GeocercaResult> ValidarAsync(Guid tenantId, Point? clienteUbicacion, double? latitud, double? longitud, int? radioClienteMts, CancellationToken cancellationToken = default);
        Task<int> ObtenerRadioGeocercaMtsAsync(Guid tenantId, CancellationToken cancellationToken = default);
        Task<int> ObtenerTiempoMinimoVisitaMinutosAsync(Guid tenantId, CancellationToken cancellationToken = default);
        Task<List<string>> ObtenerResultadosVisitaAsync(Guid tenantId, CancellationToken cancellationToken = default);
    }
}
