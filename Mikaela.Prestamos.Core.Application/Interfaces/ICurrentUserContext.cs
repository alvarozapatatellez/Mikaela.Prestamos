namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface ICurrentUserContext
    {
        string UserId { get; }
        List<string> Permissions { get; }
        bool IsPlatformOwner { get; }
    }
}
