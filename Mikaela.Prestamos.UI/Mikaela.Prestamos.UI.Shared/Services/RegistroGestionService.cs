using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class RegistroGestionService : IRegistroGestionService
    {
        private readonly IApiService _api;
        public RegistroGestionService(IApiService api) => _api = api;

        public Task<RegistroGestionDto?> CreateAsync(CreateRegistroGestionRequest request)
            => _api.PostAsync<RegistroGestionDto>("registrosgestion", request);

        public Task<List<RegistroGestionDto>> GetByGestorAsync(string gestorId, DateTime? desde = null, DateTime? hasta = null)
        {
            var query = $"registrosgestion/gestor/{Uri.EscapeDataString(gestorId)}";
            var partes = new List<string>();
            if (desde.HasValue) partes.Add($"desde={Uri.EscapeDataString(desde.Value.ToString("O"))}");
            if (hasta.HasValue) partes.Add($"hasta={Uri.EscapeDataString(hasta.Value.ToString("O"))}");
            if (partes.Count > 0) query += "?" + string.Join("&", partes);
            return _api.GetListAsync<RegistroGestionDto>(query);
        }
    }
}
