using LastLink.Receivables.Domain.Entities;

namespace LastLink.Receivables.Domain.Ports.Repositories;

public interface ICreatorBalanceRepository : IRepository<CreatorBalance>
{
    Task<CreatorBalance?> GetByCreatorIdAsync(Guid creatorId, CancellationToken cancellationToken = default);
    Task<CreatorBalance?> GetByCreatorIdWithCreatorAsync(Guid creatorId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCreatorIdAsync(Guid creatorId, CancellationToken cancellationToken = default);
    Task<CreatorBalance?> GetByCreatorIdTrackingAsync(Guid creatorId, CancellationToken cancellationToken = default);
}
