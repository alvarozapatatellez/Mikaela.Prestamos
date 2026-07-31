using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IContratoTemplateService
    {
        Task<List<ContratoTemplateDto>> GetAllAsync();
        Task<ContratoTemplateDto?> GetByIdAsync(Guid id);
        Task<ContratoTemplateDto?> CreateAsync(CreateContratoTemplateRequest request);
        Task<ContratoTemplateDto?> UpdateAsync(Guid id, UpdateContratoTemplateRequest request);
        Task<bool> DeleteAsync(Guid id);
        Task<string?> GetDefaultContentAsync(string? tipo = null);
    }
}
