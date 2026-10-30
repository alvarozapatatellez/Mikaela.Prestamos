namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Abstracción compartida para el estado y control de sincronización offline.
    /// En web es un no-op; en MAUI implementa sync real sobre SQLite.
    /// </summary>
    public interface IOfflineSyncService
    {
        bool IsOnline { get; }
        bool IsSyncing { get; }
        int PendingCount { get; }

        /// <summary>
        /// Items de la cola que ya intentaron subir y fallaron. Siguen intentandose en cada
        /// sincronizacion, asi que un valor mayor que cero significa que hay algo que el
        /// gestor no va a poder resolver solo.
        /// </summary>
        int PendingErrorCount { get; }

        /// <summary>
        /// Motivo del fallo mas reciente, para que la UI pueda explicar por que el badge
        /// sigue en rojo en vez de dejar al gestor adivinando.
        /// </summary>
        string? LastErrorMessage { get; }

        /// <summary>Último mensaje de progreso de la sincronización (texto para la barra inferior).</summary>
        string? SyncMessage { get; }

        event EventHandler? StateChanged;

        /// <summary>Indica si nunca se ha sincronizado y es necesario un setup inicial.</summary>
        Task<bool> NeedsInitialSetupAsync(CancellationToken ct = default);

        /// <summary>Ejecuta el setup inicial: crea SQLite, baja catálogos y rutas del día.</summary>
        Task RunInitialSetupAsync(IProgress<string>? progress = null, CancellationToken ct = default);

        /// <summary>Ejecuta una sincronización completa manual.</summary>
        Task RunSyncAsync(IProgress<string>? progress = null, CancellationToken ct = default);
    }

    /// <summary>No-op para proyectos web.</summary>
    public class NoOpOfflineSyncService : IOfflineSyncService
    {
        public bool IsOnline => true;
        public bool IsSyncing => false;
        public int PendingCount => 0;
        public int PendingErrorCount => 0;
        public string? LastErrorMessage => null;
        public string? SyncMessage => null;

#pragma warning disable CS0067 // El evento solo se usa en la implementación MAUI
        public event EventHandler? StateChanged;
#pragma warning restore CS0067

        public Task<bool> NeedsInitialSetupAsync(CancellationToken ct = default) => Task.FromResult(false);
        public Task RunInitialSetupAsync(IProgress<string>? progress = null, CancellationToken ct = default) => Task.CompletedTask;
        public Task RunSyncAsync(IProgress<string>? progress = null, CancellationToken ct = default) => Task.CompletedTask;
    }
}
