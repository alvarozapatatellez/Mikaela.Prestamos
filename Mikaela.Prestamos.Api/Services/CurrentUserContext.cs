using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Api.Services
{
    public class CurrentUserContext : ICurrentUserContext
    {
        private readonly ICurrentUserService _currentUserService;

        public CurrentUserContext(ICurrentUserService currentUserService)
        {
            _currentUserService = currentUserService;
        }

        public string UserId => _currentUserService.UserId;
        public List<string> Permissions => _currentUserService.Permissions;
        public bool IsPlatformOwner => _currentUserService.IsPlatformOwner;
    }
}
