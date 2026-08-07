namespace Mikaela.Prestamos.UI.Services
{
    public class ConnectivityMonitor : IConnectivityMonitor, IDisposable
    {
        public bool IsOnline => Status == NetworkStatus.Online;

        public NetworkStatus Status { get; private set; }

        public event EventHandler<NetworkStatus>? StatusChanged;

        public ConnectivityMonitor()
        {
            Status = EvaluateStatus();
            Connectivity.ConnectivityChanged += OnConnectivityChanged;
        }

        private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
        {
            var newStatus = EvaluateStatus(e.NetworkAccess);
            if (newStatus != Status)
            {
                Status = newStatus;
                StatusChanged?.Invoke(this, Status);
            }
        }

        private static NetworkStatus EvaluateStatus(NetworkAccess? access = null)
        {
            var networkAccess = access ?? Connectivity.Current.NetworkAccess;
            return networkAccess == NetworkAccess.Internet ? NetworkStatus.Online : NetworkStatus.Offline;
        }

        public void Dispose()
        {
            Connectivity.ConnectivityChanged -= OnConnectivityChanged;
        }
    }
}
