using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Services
{
    public class DataServices : IDataServices
    {
        private List<ClienteDto> _clientes = new();
        private List<GestorCobranzaDto> _gestores = new();
        private List<ParametroGeneralDto> _parametros = new();
        private List<TipoCambioDto> _tiposCambio = new();
        private List<string> _permisos = new();

        public event EventHandler? DataChanged;

        public IEnumerable<ClienteDto> GetClientes() => _clientes;
        public void SetClientes(IEnumerable<ClienteDto> clientes)
        {
            _clientes = clientes.ToList();
            DataChanged?.Invoke(this, EventArgs.Empty);
        }
        public void AddCliente(ClienteDto cliente)
        {
            var existing = _clientes.FindIndex(c => c.Id == cliente.Id);
            if (existing >= 0)
                _clientes[existing] = cliente;
            else
                _clientes.Add(cliente);
            DataChanged?.Invoke(this, EventArgs.Empty);
        }

        public IEnumerable<GestorCobranzaDto> GetGestores() => _gestores;
        public void SetGestores(IEnumerable<GestorCobranzaDto> gestores)
        {
            _gestores = gestores.ToList();
            DataChanged?.Invoke(this, EventArgs.Empty);
        }

        public IEnumerable<ParametroGeneralDto> GetParametros() => _parametros;
        public void SetParametros(IEnumerable<ParametroGeneralDto> parametros)
        {
            _parametros = parametros.ToList();
            DataChanged?.Invoke(this, EventArgs.Empty);
        }

        public IEnumerable<TipoCambioDto> GetTiposCambio() => _tiposCambio;
        public void SetTiposCambio(IEnumerable<TipoCambioDto> tiposCambio)
        {
            _tiposCambio = tiposCambio.ToList();
            DataChanged?.Invoke(this, EventArgs.Empty);
        }

        public IEnumerable<string> GetPermisos() => _permisos;
        public void SetPermisos(IEnumerable<string> permisos)
        {
            _permisos = permisos.ToList();
            DataChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
