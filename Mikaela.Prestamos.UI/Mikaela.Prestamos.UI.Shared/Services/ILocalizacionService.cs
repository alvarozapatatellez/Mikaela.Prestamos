namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>Posición GPS del dispositivo (DTO agnóstico de plataforma).</summary>
    public class LocalizacionDto
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double? Accuracy { get; set; }
        public DateTimeOffset? Timestamp { get; set; }
    }

    /// <summary>
    /// Obtiene la posición GPS actual. En MAUI usa el GPS del dispositivo;
    /// en web es un no-op que devuelve null.
    /// </summary>
    public interface ILocalizacionService
    {
        Task<LocalizacionDto?> GetCurrentAsync(CancellationToken ct = default);
    }
}
