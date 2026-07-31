using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface IContratoTemplateService
    {
        Task<List<ContratoTemplateDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ContratoTemplateDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ContratoTemplateDto> CreateAsync(CreateContratoTemplateRequest request, CancellationToken cancellationToken = default);
        Task<ContratoTemplateDto?> UpdateAsync(Guid id, UpdateContratoTemplateRequest request, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
        string GetDefaultContent(string? tipo = null);
    }
}