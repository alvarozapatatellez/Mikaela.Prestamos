namespace Mikaela.Prestamos.UI.Shared.Services;

public class ArchivoService : IArchivoService
{
    private readonly IApiService _api;

    public ArchivoService(IApiService api) => _api = api;

    public async Task<string?> ObtenerDataUriAsync(string? objectKey)
    {
        if (string.IsNullOrWhiteSpace(objectKey))
            return null;

        try
        {
            var bytes = await _api.GetBytesAsync($"archivos?objectKey={Uri.EscapeDataString(objectKey)}");
            if (bytes is not { Length: > 0 })
                return null;
            return $"data:{ContentType(objectKey)};base64,{Convert.ToBase64String(bytes)}";
        }
        catch
        {
            return null;
        }
    }

    private static string ContentType(string objectKey)
    {
        if (objectKey.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return "image/png";
        if (objectKey.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
            || objectKey.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)) return "image/jpeg";
        if (objectKey.EndsWith(".webp", StringComparison.OrdinalIgnoreCase)) return "image/webp";
        return "application/octet-stream";
    }
}