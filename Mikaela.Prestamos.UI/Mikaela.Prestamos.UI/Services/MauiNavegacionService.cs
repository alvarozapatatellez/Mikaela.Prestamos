using System.Globalization;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Navegación en la app móvil con modo turn-by-turn: detecta las apps instaladas
    /// (Waze / Google Maps) y abre la elegida hacia las coordenadas del destino.
    /// Si ninguna app está instalada, abre Google Maps en el navegador.
    /// </summary>
    public class MauiNavegacionService : INavegacionService
    {
        public async Task<IReadOnlyList<OpcionNavegacion>> ObtenerOpcionesAsync()
        {
            var opciones = new List<OpcionNavegacion>();

            if (await Launcher.Default.CanOpenAsync(new Uri("waze://?ll=0,0&navigate=yes")))
                opciones.Add(OpcionNavegacion.Waze);

            if (await Launcher.Default.CanOpenAsync(new Uri("google.navigation:q=0,0&mode=d")))
                opciones.Add(OpcionNavegacion.GoogleMaps);

            if (opciones.Count == 0)
                opciones.Add(OpcionNavegacion.GoogleMaps);

            return opciones;
        }

        public async Task NavegarAsync(OpcionNavegacion opcion, double? latitud, double? longitud, string? direccion, string? nombreDestino)
        {
            Uri? uri = null;

            if (latitud.HasValue && longitud.HasValue)
            {
                var coords = $"{latitud.Value.ToString("F6", CultureInfo.InvariantCulture)}," +
                             $"{longitud.Value.ToString("F6", CultureInfo.InvariantCulture)}";
                var label = Uri.EscapeDataString(nombreDestino ?? "Destino");
                var webUrl = $"https://www.google.com/maps/dir/?api=1&origin=current+location&destination={coords}&travelmode=driving&destination_name={label}";

                if (opcion == OpcionNavegacion.Waze)
                {
                    var waze = new Uri($"waze://?ll={coords}&navigate=yes");
                    uri = await Launcher.Default.CanOpenAsync(waze) ? waze : new Uri(webUrl);
                }
                else
                {
                    var gmaps = new Uri($"google.navigation:q={coords}&mode=d");
                    uri = await Launcher.Default.CanOpenAsync(gmaps) ? gmaps : new Uri(webUrl);
                }
            }
            else if (!string.IsNullOrWhiteSpace(direccion))
            {
                uri = new Uri($"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(direccion)}");
            }

            if (uri is not null)
                await Launcher.Default.OpenAsync(uri);
        }
    }
}
