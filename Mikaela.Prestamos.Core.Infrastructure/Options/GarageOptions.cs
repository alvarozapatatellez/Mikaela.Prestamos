namespace Mikaela.Prestamos.Core.Infrastructure.Options;

public class GarageOptions
{
    public string Endpoint { get; set; } = "https://s3.merakodesoft.com";
    public string Region { get; set; } = "garage";
    public string Product { get; set; } = "prestamos";
    public string Environment { get; set; } = "staging";
    public string? AccessKey { get; set; }
    public string? SecretKey { get; set; }
    public Dictionary<string, GarageBucketCredentials> Buckets { get; set; } = new();
}

public class GarageBucketCredentials
{
    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
}
