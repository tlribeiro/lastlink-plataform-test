using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Notifications;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LastLink.Receivables.Application.Commands.CancelAdvance;

public class CancelAdvanceCommandHandler(
    IAdvanceRequestRepository advanceRepository,
    IMediator mediator,
    ILogger<CancelAdvanceCommandHandler> logger) : IRequestHandler<CancelAdvanceCommand, AdvanceRequestDto>
{
    public async Task<AdvanceRequestDto> Handle(CancelAdvanceCommand request, CancellationToken cancellationToken)
    {
        var advance = await advanceRepository.GetByIdAsync(request.AdvanceId, cancellationToken)
            ?? throw new DomainException("Solicitação de antecipação não encontrada.");

        if (advance.Status != AdvanceStatus.Pending)
            throw new DomainException("Somente solicitações pendentes podem ser canceladas.");

        advance.Status = AdvanceStatus.Cancelled;
        advance.CancellationReason = request.Reason;

        advanceRepository.Update(advance);
        await advanceRepository.SaveChangesAsync(cancellationToken);

        await mediator.Publish(new AdvanceStatusChangedNotification(
            AdvanceRequestId: advance.Id,
            Action: "Solicitação cancelada",
            UserId: advance.CreatorId.ToString(),
            UserType: Domain.Enums.UserType.Creator,
            Note: request.Reason),
            cancellationToken);

        logger.LogInformation(
            "Solicitação de antecipação cancelada: {AdvanceId}, motivo: {Reason}",
            advance.Id, request.Reason);

        return new AdvanceRequestDto(
            Id: advance.Id,
            CreatorId: advance.CreatorId, CreatorName: null,
            GrossAmount: advance.GrossAmount,
            FeePercentage: advance.FeePercentage,
            FeeAmount: advance.FeeAmount,
            NetAmount: advance.NetAmount,
            Status: advance.Status.ToString(),
            RejectionReason: advance.RejectionReason,
            CancellationReason: advance.CancellationReason,
            ReleasedAt: advance.ReleasedAt,
            CreatedAt: advance.CreatedAt);
    }
}
