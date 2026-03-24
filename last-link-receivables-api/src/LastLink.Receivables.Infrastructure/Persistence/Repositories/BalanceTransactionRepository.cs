using System.Linq.Expressions;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Ports.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LastLink.Receivables.Infrastructure.Persistence.Repositories;

public class BalanceTransactionRepository(AppDbContext dbContext)
    : Repository<BalanceTransaction>(dbContext), IBalanceTransactionRepository
{
    public async Task<(IReadOnlyList<BalanceTransaction> Items, int TotalCount)> GetPagedAsync(
        Expression<Func<BalanceTransaction, bool>>? filter,
        int page,
        int pageSize,
        bool ascending,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking().AsQueryable();

        if (filter is not null)
            query = query.Where(filter);

        var totalCount = await query.CountAsync(cancellationToken);

        query = ascending
            ? query.OrderBy(t => t.CreatedAt)
            : query.OrderByDescending(t => t.CreatedAt);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
