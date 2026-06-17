using Microsoft.EntityFrameworkCore.Storage;

namespace Mikaela.Prestamos.Core.Infrastructure.Repository
{
    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
        Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
        Task CommitAsync(IDbContextTransaction transaction, CancellationToken cancellationToken = default);
        Task RollbackAsync(IDbContextTransaction transaction, CancellationToken cancellationToken = default);
    }
}
