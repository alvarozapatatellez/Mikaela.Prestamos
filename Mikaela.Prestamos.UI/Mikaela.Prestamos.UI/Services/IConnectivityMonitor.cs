namespace Mikaela.Prestamos.UI.Services
{
    public interface IConnectivityMonitor
    {
        bool IsOnline { get; }
        NetworkStatus Status { get; }
        event EventHandler<NetworkStatus>? StatusChanged;
    }

    public enum NetworkStatus
    {
        Online,
        Offline
    }
}
