using Microsoft.Extensions.Configuration;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    public class MauiAppInfoService : IAppInfoService
    {
        private readonly string _environment;

        public MauiAppInfoService(IConfiguration configuration)
        {
            _environment = configuration["AppEnvironment"] ?? "Unknown";
        }

        public string Nombre => AppInfo.Current.Name;
        public string Version => AppInfo.Current.VersionString;
        public string Build => AppInfo.Current.BuildString;
        public string Copyright => "Alvaro Zapata Tellez";
        public string Environment => _environment;
    }
}
