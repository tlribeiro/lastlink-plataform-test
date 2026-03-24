using LastLink.Receivables.Application.DTOs;
using MediatR;

namespace LastLink.Receivables.Application.Commands.ApproveAdvance;

public record ApproveAdvanceCommand(
    Guid AdvanceId,
    string AdminUserId) : IRequest<AdvanceRequestDto>;
