using Microsoft.JSInterop;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>Abre Google Maps en una pestaña nueva (implementación web).</summary>
    public class WebNavegacionService : INavegacionService
    {
        private readonly IJSRuntime _js;

        public WebNavegacionService(IJSRuntime js)
        {
            _js = js;
        }

        public Task<IReadOnlyList<OpcionNavegacion>> ObtenerOpcionesAsync()
        {
            return Task.FromResult<IReadOnlyList<OpcionNavegacion>>(new[] { OpcionNavegacion.GoogleMaps });
        }

        public Task NavegarAsync(OpcionNavegacion opcion, double? latitud, double? longitud, string? direccion, string? nombreDestino)
        {
            var url = ConstruirUrl(latitud, longitud, direccion, nombreDestino);
            if (url is null)
                return Task.CompletedTask;

            return _js.InvokeVoidAsync("appInterop.openExternalLink", url).AsTask();
        }

        private static string? ConstruirUrl(double? latitud, double? longitud, string? direccion, string? nombreDestino)
        {
            if (latitud.HasValue && longitud.HasValue)
            {
                var coords = $"{latitud.Value.ToString("F6", System.Globalization.CultureInfo.InvariantCulture)}," +
                             $"{longitud.Value.ToString("F6", System.Globalization.CultureInfo.InvariantCulture)}";
                var label = Uri.EscapeDataString(nombreDestino ?? "Destino");
                return $"https://www.google.com/maps/dir/?api=1&destination={coords}&origin=current+location&travelmode=driving&destination_name={label}";
            }

            if (!string.IsNullOrWhiteSpace(direccion))
                return $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(direccion)}";

            return null;
        }
    }
}
