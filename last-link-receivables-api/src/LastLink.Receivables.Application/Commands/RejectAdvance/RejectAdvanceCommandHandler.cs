using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Notifications;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LastLink.Receivables.Application.Commands.RejectAdvance;

public class RejectAdvanceCommandHandler(
    IAdvanceRequestRepository advanceRepository,
    IMediator mediator,
    ILogger<RejectAdvanceCommandHandler> logger) : IRequestHandler<RejectAdvanceCommand, AdvanceRequestDto>
{
    public async Task<AdvanceRequestDto> Handle(RejectAdvanceCommand request, CancellationToken cancellationToken)
    {
        var advance = await ValidateAdvanceExistsAsync(request.AdvanceId, cancellationToken);
        ValidateStatusIsPending(advance);

        advance.Status = AdvanceStatus.Rejected;
        advance.RejectionReason = request.Reason;

        advanceRepository.Update(advance);
        await advanceRepository.SaveChangesAsync(cancellationToken);

        await PublishStatusChangedAsync(advance, request, cancellationToken);
        LogAdvanceRejected(advance, request);

        return ToDto(advance);
    }

    private async Task<AdvanceRequest> ValidateAdvanceExistsAsync(Guid advanceId, CancellationToken cancellationToken)
    {
        return await advanceRepository.GetByIdAsync(advanceId, cancellationToken)
            ?? throw new DomainException("Solicitação de antecipação não encontrada.");
    }

    private static void ValidateStatusIsPending(AdvanceRequest advance)
    {
        if (advance.Status != AdvanceStatus.Pending)
            throw new DomainException("Somente solicitações pendentes podem ser recusadas.");
    }

    private async Task PublishStatusChangedAsync(AdvanceRequest advance, RejectAdvanceCommand request, CancellationToken cancellationToken)
    {
        await mediator.Publish(new AdvanceStatusChangedNotification(
            AdvanceRequestId: advance.Id,
            Action: "Solicitação recusada",
            UserId: request.AdminUserId,
            UserType: UserType.Admin,
            Note: request.Reason),
            cancellationToken);
    }

    private void LogAdvanceRejected(AdvanceRequest advance, RejectAdvanceCommand request)
    {
        logger.LogInformation(
            "Solicitação de antecipação recusada: {AdvanceId} por admin {AdminUserId}, motivo: {Reason}",
            advance.Id, request.AdminUserId, request.Reason);
    }

    private static AdvanceRequestDto ToDto(AdvanceRequest advance) => new(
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
