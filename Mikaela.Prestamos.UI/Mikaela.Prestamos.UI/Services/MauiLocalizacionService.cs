using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>Posición GPS real del dispositivo (MAUI).</summary>
    public class MauiLocalizacionService : ILocalizacionService
    {
        private readonly IGeolocationService _geo;

        public MauiLocalizacionService(IGeolocationService geo)
        {
            _geo = geo;
        }

        public async Task<LocalizacionDto?> GetCurrentAsync(CancellationToken ct = default)
        {
            var pos = await _geo.GetCurrentPositionAsync(ct);
            if (pos is null)
                return null;

            return new LocalizacionDto
            {
                Latitude = pos.Latitude,
                Longitude = pos.Longitude,
                Accuracy = pos.Accuracy,
                Timestamp = pos.Timestamp
            };
        }
    }
}
