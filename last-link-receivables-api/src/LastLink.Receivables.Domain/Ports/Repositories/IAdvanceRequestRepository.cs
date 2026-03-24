using System.Linq.Expressions;
using LastLink.Receivables.Domain.Entities;

namespace LastLink.Receivables.Domain.Ports.Repositories;

public interface IAdvanceRequestRepository : IRepository<AdvanceRequest>
{
    Task<bool> HasPendingByCreatorIdAsync(Guid creatorId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<AdvanceRequest> Items, int TotalCount)> GetPagedAsync(
        Expression<Func<AdvanceRequest, bool>>? filter,
        int page,
        int pageSize,
        string sortBy,
        bool ascending,
        CancellationToken cancellationToken = default);
}
