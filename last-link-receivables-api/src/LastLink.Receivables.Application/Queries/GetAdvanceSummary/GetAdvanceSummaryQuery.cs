using LastLink.Receivables.Application.DTOs;
using MediatR;

namespace LastLink.Receivables.Application.Queries.GetAdvanceSummary;

public record GetAdvanceSummaryQuery(Guid? CreatorId = null) : IRequest<AdvanceSummaryDto>;
