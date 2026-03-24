using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Ports.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LastLink.Receivables.Infrastructure.Persistence.Repositories;

public class CreatorBalanceRepository(AppDbContext dbContext)
    : Repository<CreatorBalance>(dbContext), ICreatorBalanceRepository
{
    public async Task<CreatorBalance?> GetByCreatorIdAsync(Guid creatorId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.CreatorId == creatorId, cancellationToken);
    }

    public async Task<CreatorBalance?> GetByCreatorIdWithCreatorAsync(Guid creatorId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(b => b.Creator)
            .FirstOrDefaultAsync(b => b.CreatorId == creatorId, cancellationToken);
    }

    public async Task<bool> ExistsByCreatorIdAsync(Guid creatorId, CancellationToken cancellationToken = default)
    {
        return await DbSet.AnyAsync(b => b.CreatorId == creatorId, cancellationToken);
    }

    public async Task<CreatorBalance?> GetByCreatorIdTrackingAsync(Guid creatorId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .FirstOrDefaultAsync(b => b.CreatorId == creatorId, cancellationToken);
    }
}
