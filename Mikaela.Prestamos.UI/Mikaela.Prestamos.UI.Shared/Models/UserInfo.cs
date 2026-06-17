namespace Mikaela.Prestamos.UI.Shared.Models
{
    public class UserInfo
    {
        public Guid UserId { get; set; }
        public Guid TenantId { get; set; }
        public string? TenantName { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public List<string> Roles { get; set; } = new();
        public List<string> Permissions { get; set; } = new();
    }
}