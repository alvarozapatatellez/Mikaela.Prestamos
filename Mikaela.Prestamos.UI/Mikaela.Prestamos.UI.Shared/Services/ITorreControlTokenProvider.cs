namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ITorreControlTokenProvider
    {
        Task<string?> GetAccessTokenAsync();
        Task<string?> GetHubUrlAsync();
    }
}
