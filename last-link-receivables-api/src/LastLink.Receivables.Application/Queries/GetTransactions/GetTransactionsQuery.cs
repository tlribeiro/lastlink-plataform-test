using LastLink.Receivables.Application.DTOs;
using MediatR;

namespace LastLink.Receivables.Application.Queries.GetTransactions;

public record GetTransactionsQuery(
    Guid CreatorId,
    string? Type = null,
    DateTime? DateFrom = null,
    DateTime? DateTo = null,
    int Page = 1,
    int PageSize = 10,
    string SortDirection = "desc") : IRequest<PagedResult<BalanceTransactionDto>>;
