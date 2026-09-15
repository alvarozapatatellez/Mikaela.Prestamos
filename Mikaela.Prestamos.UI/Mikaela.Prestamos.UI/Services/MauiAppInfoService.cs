using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    public class MauiAppInfoService : IAppInfoService
    {
        public string Nombre => AppInfo.Current.Name;
        public string Version => AppInfo.Current.VersionString;
        public string Build => AppInfo.Current.BuildString;
        public string Copyright => "Alvaro Zapata Tellez";
    }
}
