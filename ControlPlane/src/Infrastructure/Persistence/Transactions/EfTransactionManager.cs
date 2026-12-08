using Application.Interfaces;
using Infrastructure.Persistence.Repositories;

namespace Infrastructure.Persistence.Transactions;

public class EfTransactionManager : ITransactionManager
{
    private readonly AppDbContext _context;

    public EfTransactionManager(AppDbContext context)
    {
        _context = context;
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default
    )
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(
            cancellationToken
        );

        try
        {
            var result = await operation(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return result;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);

            throw;
        }
    }
}
