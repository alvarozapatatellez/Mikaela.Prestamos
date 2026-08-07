namespace Mikaela.Prestamos.UI.Services
{
    public interface IGeolocationService
    {
        Task<GeoPosition?> GetCurrentPositionAsync(CancellationToken ct = default);
    }

    public class GeoPosition
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double? Accuracy { get; set; }
        public DateTimeOffset Timestamp { get; set; }
    }
}
