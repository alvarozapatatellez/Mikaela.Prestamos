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
        /// <summary>Items de cola cuya pieza local ya no existe (o quedó sin Id de servidor): nada que subir, se descartan.</summary>
        public int Descartados { get; set; }
        public int Errores { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
