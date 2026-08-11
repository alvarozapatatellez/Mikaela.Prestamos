namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>App de navegación disponible para abrir el destino.</summary>
    public enum OpcionNavegacion
    {
        Waze,
        GoogleMaps
    }

    /// <summary>
    /// Abre el mapa/navegador del dispositivo hacia un destino. En MAUI expone las
    /// apps instaladas (Waze/Google Maps) para que el usuario elija; en web abre Google Maps.
    /// </summary>
    public interface INavegacionService
    {
        /// <summary>Devuelve las apps de navegación disponibles en el dispositivo.</summary>
        Task<IReadOnlyList<OpcionNavegacion>> ObtenerOpcionesAsync();

        /// <summary>
        /// Navega con la app indicada hacia el destino. Si hay coordenadas se usa la ruta
        /// punto a punto (turn-by-turn); si solo hay dirección se busca en el mapa.
        /// </summary>
        Task NavegarAsync(OpcionNavegacion opcion, double? latitud, double? longitud, string? direccion, string? nombreDestino);
    }
}
