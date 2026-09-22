namespace Mikaela.Prestamos.Core.Domain.Interfaces;

public record FileStorageResult(string ObjectKey, string PublicUrl);

public interface IFileStorageService
{
    Task<FileStorageResult> UploadAsync(
        string entityType,
        string entityId,
        string fileName,
        string base64Content,
        string? contentType = null,
        CancellationToken cancellationToken = default);

    Task<Stream?> DownloadAsync(
        string objectKey,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string objectKey,
        CancellationToken cancellationToken = default);
}
