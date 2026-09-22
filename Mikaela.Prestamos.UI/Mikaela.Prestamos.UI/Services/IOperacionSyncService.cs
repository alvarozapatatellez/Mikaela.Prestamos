namespace Mikaela.Prestamos.UI.Services
{
    public interface IOperacionSyncService
    {
        Task<OperacionSyncResult> DescargarRutasDelDiaAsync(string gestorId, IProgress<string>? progress = null, CancellationToken ct = default);
        Task<OperacionSyncResult> SincronizarCambiosPendientesAsync(CancellationToken ct = default);
    }

    public class OperacionSyncResult
    {
        public bool Success { get; set; }
        public int Descargadas { get; set; }
        public int Subidas { get; set; }
        public int Errores { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
