using System.Linq.Expressions;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;

namespace LastLink.Receivables.Application.Queries.GetTransactions;

public class GetTransactionsQueryHandler(
    IBalanceTransactionRepository transactionRepository) : IRequestHandler<GetTransactionsQuery, PagedResult<BalanceTransactionDto>>
{
    private const int MaxPageSize = 100;

    public async Task<PagedResult<BalanceTransactionDto>> Handle(GetTransactionsQuery request, CancellationToken cancellationToken)
    {
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
        var page = Math.Max(request.Page, 1);
        var ascending = request.SortDirection.Equals("asc", StringComparison.OrdinalIgnoreCase);

        var predicate = BuildFilter(request);

        var (items, totalCount) = await transactionRepository.GetPagedAsync(
            predicate, page, pageSize, ascending, cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var dtos = items.Select(ToDto).ToList();

        return new PagedResult<BalanceTransactionDto>(dtos, page, pageSize, totalCount, totalPages);
    }

    private static Expression<Func<BalanceTransaction, bool>> BuildFilter(GetTransactionsQuery request)
    {
        var predicates = new List<Expression<Func<BalanceTransaction, bool>>>
        {
            t => t.CreatorId == request.CreatorId
        };

        if (!string.IsNullOrWhiteSpace(request.Type) &&
            Enum.TryParse<TransactionType>(request.Type, true, out var type))
            predicates.Add(t => t.Type == type);

        if (request.DateFrom.HasValue)
            predicates.Add(t => t.CreatedAt >= request.DateFrom.Value.ToUniversalTime());

        if (request.DateTo.HasValue)
            predicates.Add(t => t.CreatedAt <= request.DateTo.Value.ToUniversalTime());

        return CombinePredicates(predicates);
    }

    private static Expression<Func<BalanceTransaction, bool>> CombinePredicates(
        List<Expression<Func<BalanceTransaction, bool>>> predicates)
    {
        var combined = predicates[0];

        for (var i = 1; i < predicates.Count; i++)
        {
            var parameter = Expression.Parameter(typeof(BalanceTransaction));
            var body = Expression.AndAlso(
                Expression.Invoke(combined, parameter),
                Expression.Invoke(predicates[i], parameter));
            combined = Expression.Lambda<Func<BalanceTransaction, bool>>(body, parameter);
        }

        return combined;
    }

    private static BalanceTransactionDto ToDto(BalanceTransaction t) => new(
        Id: t.Id,
        CreatorId: t.CreatorId,
        Type: t.Type.ToString(),
        Amount: t.Amount,
        FeePercentage: t.FeePercentage,
        FeeAmount: t.FeeAmount,
        NetAmount: t.NetAmount,
        Description: t.Description,
        ReferenceType: t.ReferenceType,
        ReferenceId: t.ReferenceId,
        CreatedAt: t.CreatedAt);
}
