using LastLink.Receivables.Application.DTOs;
using MediatR;

namespace LastLink.Receivables.Application.Commands.CreateAdvance;

public record CreateAdvanceCommand(
    Guid CreatorId,
    decimal Amount) : IRequest<AdvanceRequestDto>;
