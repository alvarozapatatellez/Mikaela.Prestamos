using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// GPS nativo para MAUI: solicita el permiso de ubicación, verifica que los
    /// servicios de ubicación estén activos en el dispositivo y obtiene la posición.
    ///
    /// El proveedor no entrega un fix instantáneo: con Accuracy.Best dentro de una visita
    /// puede tardar diez segundos o más,indo mal o con el GPS frío. Por eso la
    /// posición se separa del estado del dispositivo: el estado se consulta al instante y
    /// la posición se lee de una caché que se refresca sola, de modo que el flujo del gestor
    /// nunca espere a un fix salvo cuando él apretó el botón de capturar.
    /// </summary>
    public class MauiGpsService : IGpsService
    {
        // La última ubicación conocida es una propiedad del teléfono, no de un ámbito de
        // inyección: por eso es estática. Así la comparten la página de ruta, los diálogos y
        // cualquier ámbito que se cree, sin depender del lifetime del registro.
        private static double? _ultimaLat;
        private static double? _ultimaLng;
        private static double? _ultimaPrecision;
        private static DateTime _ultimaLecturaUtc = DateTime.MinValue;
        private static readonly SemaphoreSlim _candado = new(1, 1);

        /// <summary>Pide que se espere mejor precisión. Es lo correcto cuando el usuario está mirando.</summary>
        private static readonly GeolocationAccuracy PrecisionAlta = GeolocationAccuracy.Best;

        /// <summary>
        /// Precisión que converge rápido. Sirve para el rastreo en segundo plano: como corre
        /// cada pocos segundos, va convergiendo a un fix bueno sin que nadie espere.
        /// </summary>
        private static readonly GeolocationAccuracy PrecisionRastreo = GeolocationAccuracy.Medium;

        private static readonly TimeSpan EsperaAlta = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan EsperaRastreo = TimeSpan.FromSeconds(6);

        public async Task<GpsEstado> ObtenerEstadoAsync(bool pedirPermiso = true)
        {
            var estado = await ObtenerEstadoRapidoAsync(pedirPermiso);

            if (estado.Permiso == GpsPermisoEstado.Otorgado && estado.ServiciosHabilitados)
                await CapturarEn(estado, PrecisionAlta, EsperaAlta);

            return estado;
        }

        public async Task<GpsEstado> ObtenerEstadoRapidoAsync(bool pedirPermiso = true)
        {
            return new GpsEstado
            {
                Permiso = TraducirPermiso(await ResolverPermisoAsync(pedirPermiso)),
                ServiciosHabilitados = await ServiciosUbicacionHabilitadosAsync(),
            };
        }

        public async Task<GpsEstado> ObtenerPosicionAsync(TimeSpan? timeout = null)
        {
            var estado = new GpsEstado
            {
                Permiso = TraducirPermiso(await ResolverPermisoAsync(pedirPermiso: false)),
                ServiciosHabilitados = await ServiciosUbicacionHabilitadosAsync(),
            };

            if (estado.Permiso == GpsPermisoEstado.Otorgado && estado.ServiciosHabilitados)
                await CapturarEn(estado, PrecisionAlta, timeout ?? EsperaAlta);

            return estado;
        }

        public async Task<GpsEstado> ObtenerPosicionSinBloquearAsync(TimeSpan maxAge)
        {
            var estado = await ObtenerEstadoRapidoAsync(pedirPermiso: false);

            if (estado.Permiso != GpsPermisoEstado.Otorgado || !estado.ServiciosHabilitados)
                return estado;

            CopiarCache(estado);

            if (estado.PosicionObtenida && DateTime.UtcNow - _ultimaLecturaUtc <= maxAge)
                return estado;

            // Cache fría o vieja: se repone en segundo plano y esta llamada vuelve ya.
            _ = ReponerCacheEnFondoAsync();
            return estado;
        }

        /// <summary>
        /// Repone la caché sin que nadie la espere. Se usa sola, para ir teniendo una posición
        /// lista antes de que el gestor la necesite.
        /// </summary>
        public async Task<GpsEstado> RastrearEnFondoAsync(CancellationToken ct = default)
        {
            var estado = await ObtenerEstadoRapidoAsync(pedirPermiso: false);
            if (estado.Permiso != GpsPermisoEstado.Otorgado || !estado.ServiciosHabilitados)
                return estado;

            await CapturarEn(estado, PrecisionRastreo, EsperaRastreo);
            return estado;
        }

        private async Task ReponerCacheEnFondoAsync()
        {
            try
            {
                await RastrearEnFondoAsync();
            }
            catch
            {
                // Una captura en segundo plano que falla no puede romper nada: el siguiente
                // intento o la pulsación manual del gestor la resuelven.
            }
        }

        public Task AbrirAjustesAsync()
        {
#if ANDROID
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var context = Android.App.Application.Context;
                var lm = (Android.Locations.LocationManager?)context.GetSystemService(Android.Content.Context.LocationService);
                var gpsEncendido = lm?.IsProviderEnabled(Android.Locations.LocationManager.GpsProvider) == true
                                   || lm?.IsProviderEnabled(Android.Locations.LocationManager.NetworkProvider) == true;
                if (gpsEncendido)
                {
                    AppInfo.Current.ShowSettingsUI();
                }
                else
                {
                    var intent = new Android.Content.Intent(Android.Provider.Settings.ActionLocationSourceSettings);
                    intent.AddFlags(Android.Content.ActivityFlags.NewTask);
                    context.StartActivity(intent);
                }
            });
            return Task.CompletedTask;
#else
            return MainThread.InvokeOnMainThreadAsync(AppInfo.Current.ShowSettingsUI);
#endif
        }

        private static async Task<PermissionStatus> ResolverPermisoAsync(bool pedirPermiso)
        {
            var permiso = await MainThread.InvokeOnMainThreadAsync(
                () => Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>());

            if (permiso == PermissionStatus.Denied && pedirPermiso)
            {
                permiso = await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    var solicitado = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                    return solicitado;
                });
            }

            return permiso;
        }

        /// <summary>
        /// Pide una posición al proveedor y guarda el resultado en la caché. El candado evita
        /// que el rastreo en segundo plano y una captura manual se pisen entre sí.
        /// </summary>
        private static async Task CapturarEn(GpsEstado estado, GeolocationAccuracy accuracy, TimeSpan timeout)
        {
            if (!await _candado.WaitAsync(0))
                return;

            try
            {
                var location = await Geolocation.Default.GetLocationAsync(
                    new GeolocationRequest(accuracy, timeout));

                if (location is not null)
                {
                    estado.Latitud = location.Latitude;
                    estado.Longitud = location.Longitude;
                    estado.Precision = location.Accuracy;

                    _ultimaLat = location.Latitude;
                    _ultimaLng = location.Longitude;
                    _ultimaPrecision = location.Accuracy;
                    _ultimaLecturaUtc = DateTime.UtcNow;
                }
            }
            catch
            {
                // Sin posición: el estado queda sin coordenadas y el flujo sigue igual.
            }
            finally
            {
                _candado.Release();
            }
        }

        private static void CopiarCache(GpsEstado estado)
        {
            if (!_ultimaLat.HasValue || !_ultimaLng.HasValue)
                return;

            estado.Latitud = _ultimaLat;
            estado.Longitud = _ultimaLng;
            estado.Precision = _ultimaPrecision;
        }

        private static async Task<bool> ServiciosUbicacionHabilitadosAsync()
        {
#if ANDROID
            var context = Android.App.Application.Context;
            var lm = (Android.Locations.LocationManager?)context.GetSystemService(Android.Content.Context.LocationService);
            return await Task.FromResult(
                lm?.IsProviderEnabled(Android.Locations.LocationManager.GpsProvider) == true
                || lm?.IsProviderEnabled(Android.Locations.LocationManager.NetworkProvider) == true);
#else
            return await Task.FromResult(true);
#endif
        }

        private static GpsPermisoEstado TraducirPermiso(PermissionStatus status) => status switch
        {
            PermissionStatus.Granted => GpsPermisoEstado.Otorgado,
            PermissionStatus.Denied => GpsPermisoEstado.Denegado,
            PermissionStatus.Restricted => GpsPermisoEstado.Restringido,
            _ => GpsPermisoEstado.Desconocido,
        };
    }
}