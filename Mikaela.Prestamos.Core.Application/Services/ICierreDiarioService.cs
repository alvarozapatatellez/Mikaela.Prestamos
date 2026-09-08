using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface ICierreDiarioService
    {
        Task<CierreDiarioDto> UpsertAsync(UpsertCierreDiarioRequest request, CancellationToken cancellationToken = default);
        Task<List<CierreDiarioDto>> GetByGestorAsync(string gestorId, DateTime desde, DateTime hasta, CancellationToken cancellationToken = default);
        Task<List<CierreDiarioDto>> GetRangoAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default);
        Task<List<ResumenCierreMensualDto>> ResumenMensualAsync(int anio, int mes, string? gestorId, CancellationToken cancellationToken = default);
    }
}
