using Microsoft.JSInterop;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>Conectividad en web a través del estado de red del navegador.</summary>
    public class WebConexionService : IConexionService
    {
        private readonly IJSRuntime _js;

        public WebConexionService(IJSRuntime js)
        {
            _js = js;
        }

        public async Task<bool> EstaConectadoAsync()
        {
            try
            {
                return await _js.InvokeAsync<bool>("window.appInterop.isOnline");
            }
            catch
            {
                return true;
            }
        }
    }
}
