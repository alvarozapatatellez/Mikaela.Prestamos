namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface ISubscriptionLimitService
    {
        Task<int?> GetLimitAsync(string featureKey);
        Task<bool> CheckLimitAsync(string featureKey, int currentUsage);
        Task<Dictionary<string, int>> GetAllLimitsAsync();
    }
}
