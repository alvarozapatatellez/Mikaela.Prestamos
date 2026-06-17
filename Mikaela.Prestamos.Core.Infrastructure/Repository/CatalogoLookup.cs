using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface ICatalogoLookup
    {
        Task<T> GetByNameAsync<T>(string name, CancellationToken cancellationToken = default) where T : CatalogoBase;
    }

    public class CatalogoLookup : ICatalogoLookup
    {
        private readonly PrestamosDbContext _context;

        public CatalogoLookup(PrestamosDbContext context)
        {
            _context = context;
        }

        public async Task<T> GetByNameAsync<T>(string name, CancellationToken cancellationToken = default) where T : CatalogoBase
        {
            return await _context.Set<T>().FirstOrDefaultAsync(c => c.Nombre == name, cancellationToken)
                ?? throw new InvalidOperationException($"Catálogo '{typeof(T).Name}' con nombre '{name}' no encontrado");
        }
    }
}
