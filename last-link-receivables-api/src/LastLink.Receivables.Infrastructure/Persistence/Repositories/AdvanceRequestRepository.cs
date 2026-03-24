using System.Linq.Expressions;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Ports.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LastLink.Receivables.Infrastructure.Persistence.Repositories;

public class AdvanceRequestRepository(AppDbContext dbContext)
    : Repository<AdvanceRequest>(dbContext), IAdvanceRequestRepository
{
    public async Task<bool> HasPendingByCreatorIdAsync(Guid creatorId, CancellationToken cancellationToken = default)
    {
        return await DbSet.AnyAsync(
            a => a.CreatorId == creatorId && a.Status == AdvanceStatus.Pending,
            cancellationToken);
    }

    public async Task<(IReadOnlyList<AdvanceRequest> Items, int TotalCount)> GetPagedAsync(
        Expression<Func<AdvanceRequest, bool>>? filter,
        int page,
        int pageSize,
        string sortBy,
        bool ascending,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking().Include(a => a.Creator).AsQueryable();

        if (filter is not null)
            query = query.Where(filter);

        var totalCount = await query.CountAsync(cancellationToken);

        query = ApplySorting(query, sortBy, ascending);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    private static IQueryable<AdvanceRequest> ApplySorting(
        IQueryable<AdvanceRequest> query, string sortBy, bool ascending)
    {
        return sortBy.ToLowerInvariant() switch
        {
            "gross_amount" or "amount" => ascending
                ? query.OrderBy(a => a.GrossAmount)
                : query.OrderByDescending(a => a.GrossAmount),
            "net_amount" => ascending
                ? query.OrderBy(a => a.NetAmount)
                : query.OrderByDescending(a => a.NetAmount),
            "status" => ascending
                ? query.OrderBy(a => a.Status)
                : query.OrderByDescending(a => a.Status),
            _ => ascending
                ? query.OrderBy(a => a.CreatedAt)
                : query.OrderByDescending(a => a.CreatedAt)
        };
    }
}
