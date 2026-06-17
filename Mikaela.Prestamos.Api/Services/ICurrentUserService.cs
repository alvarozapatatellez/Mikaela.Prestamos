namespace Mikaela.Prestamos.Api.Services
{
    public interface ICurrentUserService
    {
        string UserId { get; }
        string? TenantId { get; }
        string? Email { get; }
        List<string> Permissions { get; }
        bool IsPlatformOwner { get; }
    }
}
