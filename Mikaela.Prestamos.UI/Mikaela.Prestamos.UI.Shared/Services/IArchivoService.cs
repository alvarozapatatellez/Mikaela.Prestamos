namespace Mikaela.Prestamos.UI.Shared.Services;

public interface IArchivoService
{
    /// <summary>
    /// Descarga el binario desde el API (proxy firmado — nunca S3 directo) y lo devuelve
    /// como data URI listo para usar en un &lt;img&gt;. Devuelve null si no se pudo obtener.
    /// </summary>
    Task<string?> ObtenerDataUriAsync(string? objectKey);
}