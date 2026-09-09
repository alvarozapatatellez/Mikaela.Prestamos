using Android.App;
using Android.Content.PM;
using Android.OS;
using Mikaela.Prestamos.UI.Services;

namespace Mikaela.Prestamos.UI
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        public override void OnRequestPermissionsResult(int requestCode, string[]? permissions, Permission[]? grantResults)
        {
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
            PermisosAndroid.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        }
    }
}
