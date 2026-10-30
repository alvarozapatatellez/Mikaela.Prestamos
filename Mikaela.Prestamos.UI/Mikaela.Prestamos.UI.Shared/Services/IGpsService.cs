namespace Mikaela.Prestamos.UI.Shared.Services
{
    public enum GpsPermisoEstado
    {
        Desconocido,
        Otorgado,
        Denegado,
        Restringido
    }

    /// <summary>Estado del GPS en el dispositivo: permiso, servicios activos y última posición.</summary>
    public class GpsEstado
    {
        public GpsPermisoEstado Permiso { get; set; } = GpsPermisoEstado.Desconocido;
        public bool ServiciosHabilitados { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public double? Precision { get; set; }
        public bool PosicionObtenida => Latitud.HasValue && Longitud.HasValue;

        public bool Problema =>
            Permiso is GpsPermisoEstado.Denegado or GpsPermisoEstado.Restringido
            || !ServiciosHabilitados;
    }

    /// <summary>
    /// Acceso al GPS del dispositivo con manejo real de permisos y estado.
    /// En MAUI usa la API nativa (Permissions + Geolocation); en web usa el navegador.
    /// </summary>
    public interface IGpsService
    {
        /// <summary>Solicita el permiso si hace falta y devuelve el estado (permiso, GPS activo y posición).</summary>
        Task<GpsEstado> ObtenerEstadoAsync(bool pedirPermiso = true);

        /// <summary>
        /// Permiso y GPS del dispositivo sin esperar un fix. Es instantáneo: solo consulta
        /// el permiso y si los servicios están encendidos. Para el arranque de la ruta, donde
        /// lo único que hace falta es avisarle al gestor que no tiene ubicación.
        /// </summary>
        Task<GpsEstado> ObtenerEstadoRapidoAsync(bool pedirPermiso = true);

        /// <summary>
        /// Posición sin bloquear: devuelve la última conocida si es más nueva que
        /// <paramref name="maxAge"/> y, si está vieja o no hay, dispara una captura en
        /// segundo plano. Nunca espera al proveedor, así que el flujo del gestor no se detiene.
        /// Por eso puede volver sin coordenadas: quien necesite una posición garantizada
        /// tiene que usar <see cref="ObtenerPosicionAsync"/>.
        /// </summary>
        Task<GpsEstado> ObtenerPosicionSinBloquearAsync(TimeSpan maxAge);

        /// <summary>
        /// Captura una posición para la caché sin avisarle a nadie: es el latido del rastreo
        /// continuo que mantiene la ubicación lista antes de que el gestor la necesite.
        /// No debe lanzar.
        /// </summary>
        Task<GpsEstado> RastrearEnFondoAsync(CancellationToken ct = default);

        /// <summary>
        /// Obtiene solo la posición actual sin cambiar permisos, esperando al proveedor.
        /// Es la captura explícita: el usuario apretó un botón, así que el tiempo de espera
        /// es visible y aceptado.
        /// </summary>
        Task<GpsEstado> ObtenerPosicionAsync(TimeSpan? timeout = null);

        /// <summary>Abre los ajustes de ubicación del dispositivo.</summary>
        Task AbrirAjustesAsync();
    }
}
