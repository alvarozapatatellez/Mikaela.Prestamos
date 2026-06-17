using System.Security.Claims;

namespace Mikaela.Prestamos.Api.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string UserId =>
            _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

        public string? TenantId =>
            _httpContextAccessor.HttpContext?.User.FindFirstValue("tenant_id");

        public string? Email =>
            _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Email);

        public List<string> Permissions =>
            _httpContextAccessor.HttpContext?.User
                .FindAll("permission")
                .Select(c => c.Value)
                .ToList() ?? [];

        public bool IsPlatformOwner =>
            _httpContextAccessor.HttpContext?.User
                .FindFirstValue("is_platform_owner") == "true";
    }
}
