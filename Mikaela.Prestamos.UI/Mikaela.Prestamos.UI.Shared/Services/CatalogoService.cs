using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class CatalogoService : ICatalogoService
    {
        private readonly IApiService _api;
        public CatalogoService(IApiService api) => _api = api;

        public Task<List<CatalogoItemDto>> GetTiposDocumentoAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/tipos-documento");
        public Task<List<CatalogoItemDto>> GetTiposPersonaAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/tipos-persona");
        public Task<List<CatalogoItemDto>> GetEstadosSolicitudAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/estados-solicitud");
        public Task<List<CatalogoItemDto>> GetEstadosPrestamoAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/estados-prestamo");
        public Task<List<CatalogoItemDto>> GetEstadosCuotaAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/estados-cuota");
        public Task<List<CatalogoItemDto>> GetMetodosPagoAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/metodos-pago");
        public Task<List<TipoPrestamoDto>> GetTiposPrestamoAsync() => _api.GetListAsync<TipoPrestamoDto>("catalogos/tipos-prestamo");
        public Task<List<CatalogoItemDto>> GetClasificacionesClienteAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/clasificaciones-cliente");
        public Task<List<CatalogoItemDto>> GetEstadosGestionCobranzaAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/estados-gestion-cobranza");
        public Task<List<CatalogoItemDto>> GetEstadosGestionClienteAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/estados-gestion-cliente");
        public Task<List<CatalogoItemDto>> GetTiposGestionAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/tipos-gestion");
        public Task<List<CatalogoItemDto>> GetEstadosAgendaAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/estados-agenda");
        public Task<List<CatalogoItemDto>> GetTiposVisitaAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/tipos-visita");
        public Task<List<CatalogoItemDto>> GetEstadosRutaAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/estados-ruta");
        public Task<List<CatalogoItemDto>> GetMonedasAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/monedas");
        public Task<List<TipoCuotaDto>> GetTiposCuotaAsync() => _api.GetListAsync<TipoCuotaDto>("catalogos/tipos-cuota");
        public Task<List<CatalogoItemDto>> GetEntidadesConsecutivoAsync() => _api.GetListAsync<CatalogoItemDto>("catalogos/entidades-consecutivo");
    }
}