using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>No-op para proyectos web: la impresión Bluetooth vive en la app móvil (Android).</summary>
    public class NoOpImpresionService : IImpresionService
    {
        public Task<List<DispositivoBluetoothDto>> ObtenerDispositivosAsync()
            => Task.FromResult(new List<DispositivoBluetoothDto>());

        public Task<ResultadoImpresion> ImprimirReciboAsync(ReciboImpresionDto recibo, string direccionMac)
            => Task.FromResult(new ResultadoImpresion
            {
                Exitoso = false,
                Mensaje = "La impresión Bluetooth está disponible solo en la app Android.",
            });

        public Task<bool> VerificarOSolicitarPermisoAsync()
            => Task.FromResult(true);

        public Task<string?> ObtenerUltimaImpresoraMacAsync()
            => Task.FromResult<string?>(null);

        public Task GuardarUltimaImpresoraAsync(string direccionMac)
            => Task.CompletedTask;
    }
}
