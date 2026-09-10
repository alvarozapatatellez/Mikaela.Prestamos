using Microsoft.Maui.Storage;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Impresión de recibos por Bluetooth Classic (SPP) usando las APIs nativas de Android.
    /// En otras plataformas (Windows/iOS) no se admite la impresión térmica Bluetooth y se
    /// devuelve un mensaje indicando que requiere Android.
    /// </summary>
    public class MauiImpresionService : IImpresionService
    {
        public Task<List<DispositivoBluetoothDto>> ObtenerDispositivosAsync()
        {
#if ANDROID
            return Task.Run(() =>
            {
                var dispositivos = new List<DispositivoBluetoothDto>();
                var adaptador = Android.Bluetooth.BluetoothAdapter.DefaultAdapter;
                if (adaptador is null || adaptador.BondedDevices is null)
                    return dispositivos;

                foreach (var dispositivo in adaptador.BondedDevices)
                {
                    dispositivos.Add(new DispositivoBluetoothDto
                    {
                        Nombre = string.IsNullOrWhiteSpace(dispositivo.Name) ? "(sin nombre)" : dispositivo.Name,
                        Mac = dispositivo.Address ?? string.Empty,
                    });
                }

                return dispositivos;
            });
#else
            return Task.FromResult(new List<DispositivoBluetoothDto>());
#endif
        }

        public Task<bool> VerificarOSolicitarPermisoAsync()
        {
#if ANDROID
            return PermisosAndroid.SolicitarAsync(Android.Manifest.Permission.BluetoothConnect, esBluetooth: true);
#else
            return Task.FromResult(true);
#endif
        }

        public Task<string?> ObtenerUltimaImpresoraMacAsync()
        {
#if ANDROID
            return Task.FromResult(Preferences.Default.Get<string?>("ultima_impresora_mac", null));
#else
            return Task.FromResult<string?>(null);
#endif
        }

        public Task GuardarUltimaImpresoraAsync(string direccionMac)
        {
#if ANDROID
            Preferences.Default.Set("ultima_impresora_mac", direccionMac);
#endif
            return Task.CompletedTask;
        }

        public async Task<ResultadoImpresion> ImprimirReciboAsync(ReciboImpresionDto recibo, string direccionMac)
        {
            if (string.IsNullOrWhiteSpace(direccionMac))
                return new ResultadoImpresion { Exitoso = false, Mensaje = "Seleccione una impresora Bluetooth." };

#if ANDROID
            var bytes = GeneradorEscPos.GenerarRecibo(recibo);
            return await Task.Run(() =>
            {
                try
                {
                    var adaptador = Android.Bluetooth.BluetoothAdapter.DefaultAdapter;
                    if (adaptador is null)
                        return new ResultadoImpresion { Exitoso = false, Mensaje = "Este dispositivo no tiene Bluetooth." };

                    var dispositivo = adaptador.GetRemoteDevice(direccionMac);
                    if (dispositivo is null)
                        return new ResultadoImpresion { Exitoso = false, Mensaje = "No se encontró la impresora seleccionada." };

                    // SPP UUID estándar para impresoras Bluetooth
                    using var socket = dispositivo.CreateRfcommSocketToServiceRecord(
                        Java.Util.UUID.FromString("00001101-0000-1000-8000-00805F9B34FB"));
                    socket.Connect();

                    using var flujo = socket.OutputStream;
                    flujo.Write(bytes, 0, bytes.Length);
                    flujo.Flush();

                    // Pequeña espera para que la impresora termine antes de cerrar el socket
                    System.Threading.Thread.Sleep(500);

                    return new ResultadoImpresion
                    {
                        Exitoso = true,
                        Mensaje = $"Recibo {recibo.NumeroRecibo} enviado a la impresora.",
                        Dispositivo = dispositivo.Name,
                    };
                }
                catch (Java.IO.IOException ex)
                {
                    return new ResultadoImpresion
                    {
                        Exitoso = false,
                        Mensaje = $"No se pudo imprimir: {ObtenerMensajeAmigable(ex)}",
                    };
                }
                catch (Exception ex)
                {
                    return new ResultadoImpresion { Exitoso = false, Mensaje = $"No se pudo imprimir: {ex.Message}" };
                }
            });
#else
            return await Task.FromResult(new ResultadoImpresion
            {
                Exitoso = false,
                Mensaje = "La impresión Bluetooth está disponible solo en la app Android."
            });
#endif
        }

#if ANDROID
        private static string ObtenerMensajeAmigable(Java.IO.IOException ex)
        {
            var msg = ex.Message ?? "";
            if (msg.Contains("Service discovery failed", StringComparison.OrdinalIgnoreCase))
                return "No se pudo conectar con la impresora. Verifique que esté encendida y cerca.";
            if (msg.Contains("connection refused", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("Socket closed", StringComparison.OrdinalIgnoreCase))
                return "La impresora rechazó la conexión. Intente nuevamente.";
            return msg;
        }
#endif
    }
}
