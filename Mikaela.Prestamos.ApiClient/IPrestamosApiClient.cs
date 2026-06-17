using Mikaela.Prestamos.ApiClient.Clients.Interfaces;

namespace Mikaela.Prestamos.ApiClient
{
    public interface IPrestamosApiClient
    {
        IClienteClient Clientes { get; }
        ISolicitudPrestamoClient Solicitudes { get; }
        IPrestamoClient Prestamos { get; }
        IPagoClient Pagos { get; }
        ITipoCambioClient TiposCambio { get; }
        IParametroClient Parametros { get; }
        ICatalogoClient Catalogos { get; }
        IGestorCobranzaClient Gestores { get; }
        IGestionCobranzaClient GestionesCobranza { get; }
        IRutaVisitaClient Rutas { get; }
    }
}