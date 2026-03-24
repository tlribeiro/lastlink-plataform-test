using LastLink.Receivables.Domain.Entities;

namespace LastLink.Receivables.Domain.Ports.Repositories;

public interface IAdvanceHistoryRepository : IRepository<AdvanceHistory>
{
    Task<IReadOnlyList<AdvanceHistory>> GetByAdvanceRequestIdAsync(Guid advanceRequestId, CancellationToken cancellationToken = default);
}
