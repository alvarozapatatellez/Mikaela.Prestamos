using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Services
{
    public class CatalogSyncResult
    {
        public string StepId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool Success { get; set; }
        public int RecordCount { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public interface ICatalogSyncService
    {
        Task<CatalogSyncResult> SyncClientesAsync(CancellationToken ct = default);
        Task<CatalogSyncResult> SyncGestoresAsync(CancellationToken ct = default);
        Task<CatalogSyncResult> SyncParametrosAsync(CancellationToken ct = default);
        Task<CatalogSyncResult> SyncTiposCambioAsync(CancellationToken ct = default);
        Task<CatalogSyncResult> SyncPermisosAsync(CancellationToken ct = default);
    }
}
