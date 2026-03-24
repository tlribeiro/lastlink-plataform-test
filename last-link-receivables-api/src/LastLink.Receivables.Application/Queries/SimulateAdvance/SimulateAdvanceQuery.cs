using LastLink.Receivables.Application.DTOs;
using MediatR;

namespace LastLink.Receivables.Application.Queries.SimulateAdvance;

public record SimulateAdvanceQuery(
    Guid CreatorId,
    decimal Amount) : IRequest<AdvanceRequestDto>;
