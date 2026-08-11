using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// GPS nativo para MAUI: solicita el permiso de ubicación, verifica que los
    /// servicios de ubicación estén activos en el dispositivo y obtiene la posición.
    /// </summary>
    public class MauiGpsService : IGpsService
    {
        public async Task<GpsEstado> ObtenerEstadoAsync(bool pedirPermiso = true)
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

            var habilitados = await ServiciosUbicacionHabilitadosAsync();

            var estado = new GpsEstado
            {
                Permiso = TraducirPermiso(permiso),
                ServiciosHabilitados = habilitados,
            };

            if (estado.Permiso == GpsPermisoEstado.Otorgado && habilitados)
                await ObtenerPosicionEn(estado);

            return estado;
        }

        public async Task<GpsEstado> ObtenerPosicionAsync()
        {
            var estado = new GpsEstado
            {
                Permiso = TraducirPermiso(await MainThread.InvokeOnMainThreadAsync(
                    () => Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>())),
                ServiciosHabilitados = await ServiciosUbicacionHabilitadosAsync(),
            };

            if (estado.Permiso == GpsPermisoEstado.Otorgado && estado.ServiciosHabilitados)
                await ObtenerPosicionEn(estado);

            return estado;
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

        private static async Task ObtenerPosicionEn(GpsEstado estado)
        {
            try
            {
                var location = await Geolocation.Default.GetLocationAsync(
                    new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(10)));

                if (location is not null)
                {
                    estado.Latitud = location.Latitude;
                    estado.Longitud = location.Longitude;
                    estado.Precision = location.Accuracy;
                }
            }
            catch
            {
                // Sin posición: el estado queda sin coordenadas.
            }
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
