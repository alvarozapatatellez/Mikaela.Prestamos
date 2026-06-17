using Mikaela.Prestamos.ApiClient.Clients.Implementations;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;

namespace Mikaela.Prestamos.ApiClient
{
    public class PrestamosApiClient : IPrestamosApiClient
    {
        private readonly HttpClient _http;

        public PrestamosApiClient(HttpClient http)
        {
            _http = http;
        }

        public IClienteClient Clientes => new ClienteClient(_http);
        public ISolicitudPrestamoClient Solicitudes => new SolicitudPrestamoClient(_http);
        public IPrestamoClient Prestamos => new PrestamoClient(_http);
        public IPagoClient Pagos => new PagoClient(_http);
        public ITipoCambioClient TiposCambio => new TipoCambioClient(_http);
        public IParametroClient Parametros => new ParametroClient(_http);
        public ICatalogoClient Catalogos => new CatalogoClient(_http);
        public IGestorCobranzaClient Gestores => new GestorCobranzaClient(_http);
        public IGestionCobranzaClient GestionesCobranza => new GestionCobranzaClient(_http);
        public IRutaVisitaClient Rutas => new RutaVisitaClient(_http);
    }
}