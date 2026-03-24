using LastLink.Receivables.Application.DTOs;
using MediatR;

namespace LastLink.Receivables.Application.Commands.RejectAdvance;

public record RejectAdvanceCommand(
    Guid AdvanceId,
    string AdminUserId,
    string Reason) : IRequest<AdvanceRequestDto>;
