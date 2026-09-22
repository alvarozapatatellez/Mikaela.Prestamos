using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Mikaela.Prestamos.Core.Domain.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Options;

namespace Mikaela.Prestamos.Core.Infrastructure.Services;

public class GarageFileStorageService : IFileStorageService
{
    private readonly GarageOptions _options;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<GarageFileStorageService> _logger;

    public GarageFileStorageService(
        IOptions<GarageOptions> options,
        ITenantContext tenantContext,
        ILogger<GarageFileStorageService> logger)
    {
        _options = options.Value;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<FileStorageResult> UploadAsync(
        string entityType,
        string entityId,
        string fileName,
        string base64Content,
        string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(base64Content))
            throw new ArgumentException("El contenido no puede estar vacío.", nameof(base64Content));

        var bucketName = GetBucketName();
        var credentials = GetBucketCredentials(bucketName);
        using var client = CreateClient(credentials);

        var (bytes, detectedContentType) = ParseBase64(base64Content);
        var finalContentType = contentType ?? detectedContentType ?? "application/octet-stream";
        var objectKey = $"{Sanitize(entityType)}/{Sanitize(entityId)}/{Sanitize(fileName)}";

        _logger.LogInformation("Subiendo {ObjectKey} al bucket {BucketName}", objectKey, bucketName);

        await client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucketName,
            Key = objectKey,
            InputStream = new MemoryStream(bytes),
            ContentType = finalContentType,
        }, cancellationToken);

        var publicUrl = $"{_options.Endpoint.TrimEnd('/')}/{bucketName}/{objectKey}";
        return new FileStorageResult(objectKey, publicUrl);
    }

    public async Task<Stream?> DownloadAsync(
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        var bucketName = GetBucketName();
        var credentials = GetBucketCredentials(bucketName);
        using var client = CreateClient(credentials);

        try
        {
            var response = await client.GetObjectAsync(bucketName, objectKey, cancellationToken);
            var memoryStream = new MemoryStream();
            await response.ResponseStream.CopyToAsync(memoryStream, cancellationToken);
            memoryStream.Position = 0;
            return memoryStream;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task DeleteAsync(
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        var bucketName = GetBucketName();
        var credentials = GetBucketCredentials(bucketName);
        using var client = CreateClient(credentials);

        await client.DeleteObjectAsync(bucketName, objectKey, cancellationToken);
    }

    private IAmazonS3 CreateClient(GarageBucketCredentials credentials)
    {
        var awsCredentials = new BasicAWSCredentials(credentials.AccessKey, credentials.SecretKey);
        var config = new AmazonS3Config
        {
            ServiceURL = _options.Endpoint,
            ForcePathStyle = true,
            AuthenticationRegion = _options.Region,
            // Garage no soporta el transfer-encoding chunked con checksums por defecto del
            // SDK (STREAMING-AWS4-HMAC-SHA256-PAYLOAD / aws-chunked + CRC32 trailers).
            // Con WHEN_REQUIRED el PUT se firma con el hash completo del cuerpo y Garage
            // lo acepta; antes devolvía 400 "Invalid payload signature".
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        };
        return new AmazonS3Client(awsCredentials, config);
    }

    private string GetBucketName()
    {
        var domain = _tenantContext.TenantDomain
            ?? throw new InvalidOperationException("No se pudo determinar el dominio del tenant actual.");

        return $"{_options.Environment}-{_options.Product}-{domain}".ToLowerInvariant();
    }

    private GarageBucketCredentials GetBucketCredentials(string bucketName)
    {
        if (_options.Buckets.TryGetValue(bucketName, out var credentials))
            return credentials;

        if (!string.IsNullOrWhiteSpace(_options.AccessKey) && !string.IsNullOrWhiteSpace(_options.SecretKey))
            return new GarageBucketCredentials { AccessKey = _options.AccessKey, SecretKey = _options.SecretKey };

        throw new InvalidOperationException($"No hay credenciales configuradas para el bucket '{bucketName}'.");
    }

    private static (byte[] Bytes, string? ContentType) ParseBase64(string base64Content)
    {
        var content = base64Content.Trim();
        var contentType = (string?)null;

        if (content.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var commaIndex = content.IndexOf(',');
            if (commaIndex > 0)
            {
                var metadata = content[..commaIndex];
                content = content[(commaIndex + 1)..];

                var semicolonIndex = metadata.IndexOf(';');
                contentType = semicolonIndex > 0
                    ? metadata[5..semicolonIndex]
                    : metadata[5..];
            }
        }

        return (Convert.FromBase64String(content), contentType);
    }

    private static string Sanitize(string value)
    {
        return value.Trim().ToLowerInvariant()
            .Replace(' ', '-')
            .Replace("\\", "-")
            .Replace("/", "-");
    }
}
