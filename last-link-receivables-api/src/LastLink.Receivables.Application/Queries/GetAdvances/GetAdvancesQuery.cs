using LastLink.Receivables.Application.DTOs;
using MediatR;

namespace LastLink.Receivables.Application.Queries.GetAdvances;

public record GetAdvancesQuery(
    Guid? CreatorId = null,
    string? Status = null,
    decimal? AmountMin = null,
    decimal? AmountMax = null,
    DateTime? DateFrom = null,
    DateTime? DateTo = null,
    int Page = 1,
    int PageSize = 10,
    string SortBy = "created_at",
    string SortDirection = "desc") : IRequest<PagedResult<AdvanceRequestDto>>;
