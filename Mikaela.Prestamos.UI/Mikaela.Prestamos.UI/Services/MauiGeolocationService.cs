namespace Mikaela.Prestamos.UI.Services
{
    public class MauiGeolocationService : IGeolocationService
    {
        public async Task<GeoPosition?> GetCurrentPositionAsync(CancellationToken ct = default)
        {
            try
            {
                var location = await Geolocation.Default.GetLocationAsync(
                    new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(10)),
                    ct);

                if (location is null)
                    return null;

                return new GeoPosition
                {
                    Latitude = location.Latitude,
                    Longitude = location.Longitude,
                    Accuracy = location.Accuracy,
                    Timestamp = location.Timestamp
                };
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
