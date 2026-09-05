using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Impresión de recibos en impresoras térmicas Bluetooth (ESC/POS).
    /// En MAUI/Android se conecta por Bluetooth Classic (SPP) e imprime los bytes ESC/POS.
    /// </summary>
    public interface IImpresionService
    {
        /// <summary>Devuelve las impresoras Bluetooth emparejadas disponibles.</summary>
        Task<List<DispositivoBluetoothDto>> ObtenerDispositivosAsync();

        /// <summary>Imprime un recibo de pago en la impresora indicada por dirección MAC.</summary>
        Task<ResultadoImpresion> ImprimirReciboAsync(ReciboImpresionDto recibo, string direccionMac);
    }
}
