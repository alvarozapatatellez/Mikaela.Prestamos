using System.Reflection;
using Microsoft.Extensions.Configuration;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Services
{
    public class WebAppInfoService : IAppInfoService
    {
        private static readonly Lazy<Version> _version = new(() =>
            Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0, 0));

        private readonly string _environment;

        public WebAppInfoService(IConfiguration configuration)
        {
            _environment = configuration["AppEnvironment"] ?? "Production";
        }

        public string Nombre => "Mikaela Préstamos";
        public string Version => $"{_version.Value.Major}.{_version.Value.Minor}.{_version.Value.Build}";
        public string Build => _version.Value.Revision.ToString();
        public string Copyright => "Alvaro Zapata Tellez";
        public string Environment => _environment;
    }
}
