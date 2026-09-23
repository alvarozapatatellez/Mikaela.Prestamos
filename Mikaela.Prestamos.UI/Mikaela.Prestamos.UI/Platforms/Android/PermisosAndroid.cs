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

        var requestCode = esBluetooth ? SoloBluetoothRequestCode : SoloCompartirRequestCode;

        try
        {
            if (ContextCompat.CheckSelfPermission(activity, permiso) == Permission.Granted)
                return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }

        // Evita solicitudes duplicadas pendientes (p. ej. botón pulsado dos veces).
        if (esBluetooth && _bluetoothPendiente is not null)
            return _bluetoothPendiente.Task;
        if (!esBluetooth && _compartirPendiente is not null)
            return _compartirPendiente.Task;

        var tcs = new TaskCompletionSource<bool>();
        if (esBluetooth)
            _bluetoothPendiente = tcs;
        else
            _compartirPendiente = tcs;

        try
        {
            ActivityCompat.RequestPermissions(activity, new[] { permiso }, requestCode);
        }
        catch
        {
            // Permiso no disponible o rechazado sin diálogo: resolver con rechazo para no bloquear la UI.
            if (esBluetooth)
                _bluetoothPendiente = null;
            else
                _compartirPendiente = null;
            return Task.FromResult(false);
        }

        // Seguridad: si Android nunca entrega el resultado (p. ej. permiso desconocido en API antigua),
        // resolver con rechazo tras un tiempo para que la UI no quede esperando para siempre.
        return ResolverConTopeAsync(tcs.Task);
    }

    private static async Task<bool> ResolverConTopeAsync(Task<bool> tarea, int segundos = 30)
    {
        var ganador = await Task.WhenAny(tarea, Task.Delay(TimeSpan.FromSeconds(segundos)));
        return ganador == tarea ? await tarea : false;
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