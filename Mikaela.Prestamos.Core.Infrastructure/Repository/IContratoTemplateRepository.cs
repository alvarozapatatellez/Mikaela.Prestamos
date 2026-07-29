using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IContratoTemplateRepository : IBaseRepository<ContratoTemplate>
    {
        Task<ContratoTemplate?> GetActivaByTipoAsync(string tipoContrato, CancellationToken cancellationToken = default);
        Task<List<ContratoTemplate>> GetByTipoAsync(string tipoContrato, CancellationToken cancellationToken = default);
    }
}