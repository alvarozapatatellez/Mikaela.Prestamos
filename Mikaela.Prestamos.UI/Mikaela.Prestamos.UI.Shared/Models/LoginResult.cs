namespace Mikaela.Prestamos.UI.Shared.Models
{
    public class LoginResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public UserInfo? User { get; set; }
    }
}