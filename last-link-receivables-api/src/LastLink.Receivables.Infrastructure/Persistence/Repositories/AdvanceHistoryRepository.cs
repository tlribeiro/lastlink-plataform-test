using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Ports.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LastLink.Receivables.Infrastructure.Persistence.Repositories;

public class AdvanceHistoryRepository(AppDbContext dbContext)
    : Repository<AdvanceHistory>(dbContext), IAdvanceHistoryRepository
{
    public async Task<IReadOnlyList<AdvanceHistory>> GetByAdvanceRequestIdAsync(
        Guid advanceRequestId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(h => h.AdvanceRequestId == advanceRequestId)
            .OrderBy(h => h.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
