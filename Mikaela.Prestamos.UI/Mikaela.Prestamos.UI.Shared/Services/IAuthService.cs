using Mikaela.Prestamos.UI.Shared.Models;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IAuthService
    {
        Task<LoginResult> LoginAsync(string email, string password, bool rememberMe = false);
        Task LogoutAsync();
        Task<UserInfo?> GetCurrentUserAsync();
        Task<bool> IsAuthenticatedAsync();
        Task<bool> GetRememberMeAsync();
        Task<string?> GetSavedEmailAsync();
    }
}