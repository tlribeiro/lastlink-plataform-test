using LastLink.Receivables.Application.DTOs;
using MediatR;

namespace LastLink.Receivables.Application.Commands.CancelAdvance;

public record CancelAdvanceCommand(
    Guid AdvanceId,
    string Reason) : IRequest<AdvanceRequestDto>;
