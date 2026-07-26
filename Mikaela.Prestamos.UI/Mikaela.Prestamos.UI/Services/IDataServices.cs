using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Services
{
    public interface IDataServices
    {
        IEnumerable<ClienteDto> GetClientes();
        void SetClientes(IEnumerable<ClienteDto> clientes);
        void AddCliente(ClienteDto cliente);

        IEnumerable<GestorCobranzaDto> GetGestores();
        void SetGestores(IEnumerable<GestorCobranzaDto> gestores);

        IEnumerable<ParametroGeneralDto> GetParametros();
        void SetParametros(IEnumerable<ParametroGeneralDto> parametros);

        IEnumerable<TipoCambioDto> GetTiposCambio();
        void SetTiposCambio(IEnumerable<TipoCambioDto> tiposCambio);

        IEnumerable<string> GetPermisos();
        void SetPermisos(IEnumerable<string> permisos);

        event EventHandler? DataChanged;
    }
}
