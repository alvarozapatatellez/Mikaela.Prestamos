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

        /// <summary>Obtiene solo la posición actual sin cambiar permisos.</summary>
        Task<GpsEstado> ObtenerPosicionAsync();

        /// <summary>Abre los ajustes de ubicación del dispositivo.</summary>
        Task AbrirAjustesAsync();
    }
}
