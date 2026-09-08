using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ICierreDiarioService
    {
        Task<CierreDiarioDto?> UpsertAsync(UpsertCierreDiarioRequest request);
        Task<List<CierreDiarioDto>> GetByGestorAsync(string gestorId, DateTime? desde = null, DateTime? hasta = null);
        Task<List<CierreDiarioDto>> GetByRangoAsync(DateTime desde, DateTime hasta);
        Task<List<ResumenCierreMensualDto>> ResumenMensualAsync(int anio, int mes, string? gestorId = null);
    }
}
