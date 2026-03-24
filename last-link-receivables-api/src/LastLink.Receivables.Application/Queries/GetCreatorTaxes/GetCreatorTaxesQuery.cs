using LastLink.Receivables.Application.DTOs;
using MediatR;

namespace LastLink.Receivables.Application.Queries.GetCreatorTaxes;

public record GetCreatorTaxesQuery(
    string? CreatorName = null,
    int Page = 1,
    int PageSize = 10) : IRequest<PagedResult<CreatorTaxDto>>;
