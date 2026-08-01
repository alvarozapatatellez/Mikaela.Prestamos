namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface IZonaHorariaService
    {
        Task<TimeZoneInfo> ObtenerZonaHorariaAsync(Guid? tenantId = null, CancellationToken cancellationToken = default);
        Task<DateTime> ObtenerAhoraLocalAsync(Guid? tenantId = null, CancellationToken cancellationToken = default);
        Task<DateTime> ObtenerHoyLocalAsync(Guid? tenantId = null, CancellationToken cancellationToken = default);
        Task<DateTime> ObtenerHoyInicioUtcAsync(Guid? tenantId = null, CancellationToken cancellationToken = default);
        Task<DateTime> ConvertirLocalAUtoAsync(DateTime local, Guid? tenantId = null, CancellationToken cancellationToken = default);
        Task<DateTime> ConvertirUtoALocalAsync(DateTime utc, Guid? tenantId = null, CancellationToken cancellationToken = default);
    }
}
