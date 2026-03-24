using LastLink.Receivables.Application.DTOs;
using MediatR;

namespace LastLink.Receivables.Application.Queries.GetBalanceSummary;

public record GetBalanceSummaryQuery(Guid? CreatorId = null) : IRequest<BalanceSummaryDto>;
