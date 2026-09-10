using Android.Content.PM;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Microsoft.Maui.ApplicationModel;

namespace Mikaela.Prestamos.UI.Services;

/// <summary>
/// Solicitud de permisos de runtime de Android (Android 12+ BLUETOOTH_CONNECT para imprimir,
/// y escritura externa legacy (API &lt; 29) para compartir), con espera del resultado vía MainActivity.
/// </summary>
internal static class PermisosAndroid
{
    private const int SoloBluetoothRequestCode = 1001;
    private const int SoloCompartirRequestCode = 1002;

    private static TaskCompletionSource<bool>? _bluetoothPendiente;
    private static TaskCompletionSource<bool>? _compartirPendiente;

    public static Task<bool> SolicitarAsync(string permiso, bool esBluetooth)
    {
        var activity = Platform.CurrentActivity;
        if (activity is null)
            return Task.FromResult(false);

        if (ContextCompat.CheckSelfPermission(activity, permiso) == Permission.Granted)
            return Task.FromResult(true);

        var tcs = new TaskCompletionSource<bool>();
        if (esBluetooth)
            _bluetoothPendiente = tcs;
        else
            _compartirPendiente = tcs;

        ActivityCompat.RequestPermissions(activity, new[] { permiso }, esBluetooth ? SoloBluetoothRequestCode : SoloCompartirRequestCode);
        return tcs.Task;
    }

    internal static void OnRequestPermissionsResult(int requestCode, string[]? permissions, Permission[]? grantResults)
    {
        var otorgado = grantResults is { Length: > 0 } && grantResults[0] == Permission.Granted;

        if (requestCode == SoloBluetoothRequestCode)
        {
            _bluetoothPendiente?.TrySetResult(otorgado);
            _bluetoothPendiente = null;
        }
        else if (requestCode == SoloCompartirRequestCode)
        {
            _compartirPendiente?.TrySetResult(otorgado);
            _compartirPendiente = null;
        }
    }
}