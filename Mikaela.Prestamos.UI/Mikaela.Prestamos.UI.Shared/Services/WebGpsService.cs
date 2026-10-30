using Microsoft.JSInterop;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// GPS en web a través del navegador: la llamada a getCurrentPosition dispara
    /// el diálogo de permiso del navegador. Los ajustes no aplican en web.
    ///
    /// En web el navegador ya entrega una posición cacheada de forma inmediata y el
    /// diálogo de permiso se resuelve solo, así que la caché propia no aporta nada:
    /// ObtenerPosicionSinBloquearAsync delega en la llamada normal.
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

        public async Task<GpsEstado> ObtenerEstadoRapidoAsync(bool pedirPermiso = true)
        {
            // El navegador no expone el permiso de ubicación sin pedir la posición, y la
            // llamada es inmediata. Se devuelve el estado completo.
            return await ObtenerEstadoAsync(pedirPermiso);
        }

        public async Task<GpsEstado> ObtenerPosicionAsync(TimeSpan? timeout = null)
        {
            return await ObtenerEstadoAsync(pedirPermiso: false);
        }

        public async Task<GpsEstado> ObtenerPosicionSinBloquearAsync(TimeSpan maxAge)
        {
            return await ObtenerEstadoAsync(pedirPermiso: false);
        }

        public async Task<GpsEstado> RastrearEnFondoAsync(CancellationToken ct = default)
        {
            // El navegador ya entrega su propia posicion cacheada y consultarla en bucle solo
            // gastaria bateria y volveria a preguntar el permiso. No hay nada que rastrear aqui.
            return await ObtenerEstadoRapidoAsync(pedirPermiso: false);
        }

        public Task AbrirAjustesAsync() => Task.CompletedTask;

        private class WebGpsPosicion
        {
            public double lat { get; set; }
            public double lng { get; set; }
        }
    }
}