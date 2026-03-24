using System.Linq.Expressions;
using LastLink.Receivables.Domain.Entities;

namespace LastLink.Receivables.Domain.Ports.Repositories;

public interface IBalanceTransactionRepository : IRepository<BalanceTransaction>
{
    Task<(IReadOnlyList<BalanceTransaction> Items, int TotalCount)> GetPagedAsync(
        Expression<Func<BalanceTransaction, bool>>? filter,
        int page,
        int pageSize,
        bool ascending,
        CancellationToken cancellationToken = default);
}
