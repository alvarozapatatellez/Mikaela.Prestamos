using Microsoft.EntityFrameworkCore.Storage;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
        void DetectChanges();
        Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
        Task CommitAsync(IDbContextTransaction transaction, CancellationToken cancellationToken = default);
        Task RollbackAsync(IDbContextTransaction transaction, CancellationToken cancellationToken = default);
        Task AddRangeAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class;
        void RemoveRange<T>(IEnumerable<T> entities) where T : class;
    }
}
