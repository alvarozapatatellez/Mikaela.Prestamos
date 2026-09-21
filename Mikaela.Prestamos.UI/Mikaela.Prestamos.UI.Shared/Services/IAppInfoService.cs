namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IAppInfoService
    {
        string Nombre { get; }
        string Version { get; }
        string Build { get; }
        string Copyright { get; }
        string Environment { get; }
    }
}
