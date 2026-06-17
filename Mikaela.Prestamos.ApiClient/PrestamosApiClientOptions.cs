namespace Mikaela.Prestamos.ApiClient
{
    public class PrestamosApiClientOptions
    {
        public string ApiUrl { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 30;
    }
}