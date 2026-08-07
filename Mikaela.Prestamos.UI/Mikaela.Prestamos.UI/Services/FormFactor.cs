using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    public class FormFactor : IFormFactor
    {
        public string GetFormFactor()
        {
            // Todos los targets de este proyecto son MAUI (Android, iOS, Windows, MacCatalyst).
            return "Maui";
        }

        public string GetPlatform()
        {
            return DeviceInfo.Platform.ToString() + " - " + DeviceInfo.VersionString;
        }
    }
}
