using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class ContratoTemplateService : IContratoTemplateService
    {
        private readonly IApiService _api;
        public ContratoTemplateService(IApiService api) => _api = api;

        public Task<List<ContratoTemplateDto>> GetAllAsync() => _api.GetListAsync<ContratoTemplateDto>("ContratoTemplates");
        public Task<ContratoTemplateDto?> GetByIdAsync(Guid id) => _api.GetAsync<ContratoTemplateDto>($"ContratoTemplates/{id}");
        public Task<ContratoTemplateDto?> CreateAsync(CreateContratoTemplateRequest request) => _api.PostAsync<ContratoTemplateDto>("ContratoTemplates", request);
        public Task<ContratoTemplateDto?> UpdateAsync(Guid id, UpdateContratoTemplateRequest request) => _api.PutAsync<ContratoTemplateDto>($"ContratoTemplates/{id}", request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync($"ContratoTemplates/{id}");
        public Task<string?> GetDefaultContentAsync(string? tipo = null) =>
            _api.GetAsync<string>(string.IsNullOrWhiteSpace(tipo)
                ? "ContratoTemplates/default"
                : $"ContratoTemplates/default?tipo={Uri.EscapeDataString(tipo)}");
    }
}
