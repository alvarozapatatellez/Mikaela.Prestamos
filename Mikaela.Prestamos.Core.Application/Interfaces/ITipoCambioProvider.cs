namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public class TipoCambioResult
    {
        public decimal Tasa { get; set; }
        public string Fuente { get; set; } = "manual";
    }

    public interface ITipoCambioProvider
    {
        Task<TipoCambioResult> GetTasaAsync(Guid monedaOrigenId, Guid monedaDestinoId, Guid tenantId);
    }
}
