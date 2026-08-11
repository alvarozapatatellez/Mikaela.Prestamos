using Microsoft.JSInterop;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// GPS en web a través del navegador: la llamada a getCurrentPosition dispara
    /// el diálogo de permiso del navegador. Los ajustes no aplican en web.
    /// </summary>
    public class WebGpsService : IGpsService
    {
        private readonly IJSRuntime _js;

        public WebGpsService(IJSRuntime js)
        {
            _js = js;
        }

        public async Task<GpsEstado> ObtenerEstadoAsync(bool pedirPermiso = true)
        {
            var estado = new GpsEstado();
            try
            {
                var pos = await _js.InvokeAsync<WebGpsPosicion>("window.appInterop.getCurrentPosition");
                estado.Permiso = GpsPermisoEstado.Otorgado;
                estado.ServiciosHabilitados = true;
                estado.Latitud = pos.lat;
                estado.Longitud = pos.lng;
            }
            catch
            {
                estado.Permiso = GpsPermisoEstado.Denegado;
                estado.ServiciosHabilitados = false;
            }
            return estado;
        }

        public Task<GpsEstado> ObtenerPosicionAsync() => ObtenerEstadoAsync(false);

        public Task AbrirAjustesAsync() => Task.CompletedTask;

        private class WebGpsPosicion
        {
            public double lat { get; set; }
            public double lng { get; set; }
        }
    }
}
