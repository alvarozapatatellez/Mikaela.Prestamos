using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ICatalogoService
    {
        Task<List<CatalogoItemDto>> GetTiposDocumentoAsync();
        Task<List<CatalogoItemDto>> GetTiposPersonaAsync();
        Task<List<CatalogoItemDto>> GetEstadosSolicitudAsync();
        Task<List<CatalogoItemDto>> GetEstadosPrestamoAsync();
        Task<List<CatalogoItemDto>> GetEstadosCuotaAsync();
        Task<List<CatalogoItemDto>> GetMetodosPagoAsync();
        Task<List<TipoPrestamoDto>> GetTiposPrestamoAsync();
        Task<List<CatalogoItemDto>> GetClasificacionesClienteAsync();
        Task<List<CatalogoItemDto>> GetEstadosGestionCobranzaAsync();
        Task<List<CatalogoItemDto>> GetEstadosGestionClienteAsync();
        Task<List<CatalogoItemDto>> GetTiposGestionAsync();
        Task<List<CatalogoItemDto>> GetEstadosAgendaAsync();
        Task<List<CatalogoItemDto>> GetTiposVisitaAsync();
        Task<List<CatalogoItemDto>> GetEstadosRutaAsync();
        Task<List<CatalogoItemDto>> GetMonedasAsync();
        Task<List<TipoCuotaDto>> GetTiposCuotaAsync();
        Task<List<CatalogoItemDto>> GetEntidadesConsecutivoAsync();
    }
}