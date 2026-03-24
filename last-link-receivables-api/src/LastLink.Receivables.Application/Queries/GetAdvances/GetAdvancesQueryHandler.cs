using System.Linq.Expressions;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;

namespace LastLink.Receivables.Application.Queries.GetAdvances;

public class GetAdvancesQueryHandler(
    IAdvanceRequestRepository advanceRepository) : IRequestHandler<GetAdvancesQuery, PagedResult<AdvanceRequestDto>>
{
    private const int MaxPageSize = 100;

    public async Task<PagedResult<AdvanceRequestDto>> Handle(GetAdvancesQuery request, CancellationToken cancellationToken)
    {
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
        var page = Math.Max(request.Page, 1);
        var ascending = request.SortDirection.Equals("asc", StringComparison.OrdinalIgnoreCase);

        var predicate = BuildFilter(request);

        var (items, totalCount) = await advanceRepository.GetPagedAsync(
            predicate, page, pageSize, request.SortBy, ascending, cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var dtos = items.Select(ToDto).ToList();

        return new PagedResult<AdvanceRequestDto>(dtos, page, pageSize, totalCount, totalPages);
    }

    private static Expression<Func<AdvanceRequest, bool>>? BuildFilter(GetAdvancesQuery request)
    {
        var predicates = new List<Expression<Func<AdvanceRequest, bool>>>();

        if (request.CreatorId.HasValue)
            predicates.Add(a => a.CreatorId == request.CreatorId.Value);

        if (!string.IsNullOrWhiteSpace(request.Status) &&
            Enum.TryParse<AdvanceStatus>(request.Status, true, out var status))
            predicates.Add(a => a.Status == status);

        if (request.AmountMin.HasValue)
            predicates.Add(a => a.GrossAmount >= request.AmountMin.Value);

        if (request.AmountMax.HasValue)
            predicates.Add(a => a.GrossAmount <= request.AmountMax.Value);

        if (request.DateFrom.HasValue)
            predicates.Add(a => a.CreatedAt >= request.DateFrom.Value.ToUniversalTime());

        if (request.DateTo.HasValue)
            predicates.Add(a => a.CreatedAt <= request.DateTo.Value.ToUniversalTime());

        if (predicates.Count == 0)
            return null;

        return CombinePredicates(predicates);
    }

    private static Expression<Func<AdvanceRequest, bool>> CombinePredicates(
        List<Expression<Func<AdvanceRequest, bool>>> predicates)
    {
        var combined = predicates[0];

        for (var i = 1; i < predicates.Count; i++)
        {
            var parameter = Expression.Parameter(typeof(AdvanceRequest));
            var body = Expression.AndAlso(
                Expression.Invoke(combined, parameter),
                Expression.Invoke(predicates[i], parameter));
            combined = Expression.Lambda<Func<AdvanceRequest, bool>>(body, parameter);
        }

        return combined;
    }

    private static AdvanceRequestDto ToDto(AdvanceRequest advance) => new(
        Id: advance.Id,
        CreatorId: advance.CreatorId, CreatorName: advance.Creator?.Name,
        GrossAmount: advance.GrossAmount,
        FeePercentage: advance.FeePercentage,
        FeeAmount: advance.FeeAmount,
        NetAmount: advance.NetAmount,
        Status: advance.Status.ToString(),
        RejectionReason: advance.RejectionReason,
        CancellationReason: advance.CancellationReason,
        ReleasedAt: advance.ReleasedAt,
        CreatedAt: advance.CreatedAt);
}
