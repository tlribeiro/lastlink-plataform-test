using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Notifications;
using LastLink.Receivables.Application.Services;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LastLink.Receivables.Application.Commands.CreateAdvance;

public class CreateAdvanceCommandHandler(
    IAdvanceRequestRepository advanceRepository,
    ICreatorBalanceRepository balanceRepository,
    IAdvanceCalculationService calculationService,
    IMediator mediator,
    ILogger<CreateAdvanceCommandHandler> logger) : IRequestHandler<CreateAdvanceCommand, AdvanceRequestDto>
{
    public async Task<AdvanceRequestDto> Handle(CreateAdvanceCommand request, CancellationToken cancellationToken)
    {
        await ValidatePendingBalanceAsync(request.CreatorId, request.Amount, cancellationToken);
        await ValidateNoPendingAdvanceAsync(request.CreatorId, cancellationToken);

        var simulation = await calculationService.CalculateAsync(request.CreatorId, request.Amount, cancellationToken);

        var advance = new AdvanceRequest
        {
            CreatorId = request.CreatorId,
            GrossAmount = simulation.GrossAmount,
            FeePercentage = simulation.FeePercentage,
            FeeAmount = simulation.FeeAmount,
            NetAmount = simulation.NetAmount,
            Status = AdvanceStatus.Pending
        };

        await advanceRepository.AddAsync(advance, cancellationToken);
        await advanceRepository.SaveChangesAsync(cancellationToken);

        await PublishStatusChangedAsync(advance, cancellationToken);
        LogAdvanceCreated(advance);

        return ToDto(advance);
    }

    private async Task ValidatePendingBalanceAsync(Guid creatorId, decimal amount, CancellationToken cancellationToken)
    {
        var balance = await balanceRepository.GetByCreatorIdAsync(creatorId, cancellationToken);
        if (balance is null || balance.PendingBalance < amount)
            throw new DomainException("Saldo a liberar insuficiente para antecipação.");
    }

    private async Task ValidateNoPendingAdvanceAsync(Guid creatorId, CancellationToken cancellationToken)
    {
        var hasPending = await advanceRepository.HasPendingByCreatorIdAsync(creatorId, cancellationToken);
        if (hasPending)
            throw new DomainException("Já existe uma solicitação de antecipação pendente.");
    }

    private async Task PublishStatusChangedAsync(AdvanceRequest advance, CancellationToken cancellationToken)
    {
        await mediator.Publish(new AdvanceStatusChangedNotification(
            AdvanceRequestId: advance.Id,
            Action: "Solicitação criada",
            UserId: advance.CreatorId.ToString(),
            UserType: UserType.Creator,
            Note: $"Valor bruto: R$ {advance.GrossAmount:N2}, líquido: R$ {advance.NetAmount:N2}"),
            cancellationToken);
    }

    private void LogAdvanceCreated(AdvanceRequest advance)
    {
        logger.LogInformation(
            "Solicitação de antecipação criada: {AdvanceId} para creator {CreatorId}, valor bruto {GrossAmount}, líquido {NetAmount}",
            advance.Id, advance.CreatorId, advance.GrossAmount, advance.NetAmount);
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
