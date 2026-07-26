using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class SupervisorGestorService : ISupervisorGestorService
    {
        private readonly IApiService _api;
        public SupervisorGestorService(IApiService api) => _api = api;

        public Task<List<SupervisorAsignacionDto>> GetAllAsync() => _api.GetListAsync<SupervisorAsignacionDto>("supervisor-assignments");
        public Task<List<SupervisorAsignacionDto>> GetBySupervisorAsync(string supervisorAuthUserId) => _api.GetListAsync<SupervisorAsignacionDto>($"supervisor-assignments/by-supervisor/{Uri.EscapeDataString(supervisorAuthUserId)}");
        public Task<List<SupervisorInfoDto>> GetSupervisorsOfGestorAsync(string gestorAuthUserId) => _api.GetListAsync<SupervisorInfoDto>($"supervisor-assignments/of-gestor/{Uri.EscapeDataString(gestorAuthUserId)}");
        public Task<bool> AssignGestorAsync(AssignSupervisorGestorRequest request) => _api.PostAsync<bool>("supervisor-assignments", request);
        public Task<bool> RemoveAssignmentAsync(Guid id) => _api.DeleteAsync($"supervisor-assignments/{id}");
        public Task<bool> RemoveAssignmentByUsersAsync(string supervisorAuthUserId, string subordinateAuthUserId) => _api.DeleteAsync($"supervisor-assignments/by-users?supervisorAuthUserId={Uri.EscapeDataString(supervisorAuthUserId)}&subordinateAuthUserId={Uri.EscapeDataString(subordinateAuthUserId)}");
    }
}
