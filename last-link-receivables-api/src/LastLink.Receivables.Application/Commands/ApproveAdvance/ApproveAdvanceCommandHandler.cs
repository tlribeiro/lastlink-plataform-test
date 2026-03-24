using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Interfaces;
using LastLink.Receivables.Application.Messages;
using LastLink.Receivables.Application.Notifications;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LastLink.Receivables.Application.Commands.ApproveAdvance;

public class ApproveAdvanceCommandHandler(
    IAdvanceRequestRepository advanceRepository,
    ICreatorBalanceRepository balanceRepository,
    IServiceBusPublisher serviceBusPublisher,
    IServiceBusSettings serviceBusSettings,
    IMediator mediator,
    ILogger<ApproveAdvanceCommandHandler> logger) : IRequestHandler<ApproveAdvanceCommand, AdvanceRequestDto>
{
    public async Task<AdvanceRequestDto> Handle(ApproveAdvanceCommand request, CancellationToken cancellationToken)
    {
        var advance = await ValidateAdvanceExistsAsync(request.AdvanceId, cancellationToken);
        ValidateStatusIsPending(advance);
        await ValidatePendingBalanceAsync(advance, cancellationToken);

        advance.Status = AdvanceStatus.Approved;

        advanceRepository.Update(advance);
        await advanceRepository.SaveChangesAsync(cancellationToken);

        await PublishToServiceBusAsync(advance, cancellationToken);
        await PublishStatusChangedAsync(advance, request.AdminUserId, cancellationToken);
        LogAdvanceApproved(advance, request.AdminUserId);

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
            throw new DomainException("Somente solicitações pendentes podem ser aprovadas.");
    }

    private async Task ValidatePendingBalanceAsync(AdvanceRequest advance, CancellationToken cancellationToken)
    {
        var balance = await balanceRepository.GetByCreatorIdAsync(advance.CreatorId, cancellationToken);
        if (balance is null || balance.PendingBalance < advance.GrossAmount)
            throw new DomainException("Saldo a liberar insuficiente para aprovar a antecipação.");
    }

    private async Task PublishToServiceBusAsync(AdvanceRequest advance, CancellationToken cancellationToken)
    {
        var message = new AdvanceProcessingMessage(advance.Id);
        await serviceBusPublisher.PublishAsync(
            serviceBusSettings.AdvanceProcessingQueue, message, advance.CreatorId.ToString(), cancellationToken);
    }

    private async Task PublishStatusChangedAsync(AdvanceRequest advance, string adminUserId, CancellationToken cancellationToken)
    {
        await mediator.Publish(new AdvanceStatusChangedNotification(
            AdvanceRequestId: advance.Id,
            Action: "Solicitação aprovada",
            UserId: adminUserId,
            UserType: UserType.Admin),
            cancellationToken);
    }

    private void LogAdvanceApproved(AdvanceRequest advance, string adminUserId)
    {
        logger.LogInformation(
            "Solicitação de antecipação aprovada: {AdvanceId} por admin {AdminUserId}",
            advance.Id, adminUserId);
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
