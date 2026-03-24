using LastLink.Receivables.Application.Notifications;
using LastLink.Receivables.Application.Services;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Ports.Repositories;
using LastLink.Receivables.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LastLink.Receivables.Infrastructure.Services;

public class AdvanceProcessingService(
    IAdvanceRequestRepository advanceRepository,
    ICreatorBalanceRepository balanceRepository,
    IPlatformAccountRepository platformRepository,
    AppDbContext dbContext,
    IMediator mediator,
    ILogger<AdvanceProcessingService> logger) : IAdvanceProcessingService
{
    public async Task ProcessAsync(Guid advanceId, CancellationToken cancellationToken = default)
    {
        var advance = await ValidateAdvanceAsync(advanceId, cancellationToken);
        if (advance is null) return;

        var balance = await LoadBalanceAsync(advance, cancellationToken);
        ValidatePendingBalance(advance, balance);

        var platformAccount = await platformRepository.GetSingleAsync(cancellationToken);

        await ExecuteBalanceMovementAsync(advance, balance, platformAccount, cancellationToken);
    }

    private async Task<AdvanceRequest?> ValidateAdvanceAsync(Guid advanceId, CancellationToken cancellationToken)
    {
        var advance = await advanceRepository.GetByIdAsync(advanceId, cancellationToken);

        if (advance is null)
        {
            logger.LogWarning("Antecipação {AdvanceId} não encontrada. Ignorando.", advanceId);
            return null;
        }

        if (advance.Status != AdvanceStatus.Approved)
        {
            logger.LogWarning("Antecipação {AdvanceId} com status {Status}, esperado Approved. Ignorando.", advanceId, advance.Status);
            return null;
        }

        if (advance.ReleasedAt is not null)
        {
            logger.LogWarning("Antecipação {AdvanceId} já foi liberada em {ReleasedAt}. Ignorando duplicata.", advanceId, advance.ReleasedAt);
            return null;
        }

        return advance;
    }

    private async Task<CreatorBalance> LoadBalanceAsync(AdvanceRequest advance, CancellationToken cancellationToken)
    {
        return await balanceRepository.GetByCreatorIdTrackingAsync(advance.CreatorId, cancellationToken)
            ?? throw new InvalidOperationException($"Saldo não encontrado para creator {advance.CreatorId}.");
    }

    private static void ValidatePendingBalance(AdvanceRequest advance, CreatorBalance balance)
    {
        if (balance.PendingBalance < advance.GrossAmount)
            throw new InvalidOperationException(
                $"Saldo a liberar insuficiente. Pendente: {balance.PendingBalance}, Solicitado: {advance.GrossAmount}");
    }

    private async Task ExecuteBalanceMovementAsync(
        AdvanceRequest advance, CreatorBalance balance, PlatformAccount platformAccount, CancellationToken cancellationToken)
    {
        var previousPending = balance.PendingBalance;
        var previousAvailable = balance.AvailableBalance;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await mediator.Publish(new AdvanceStatusChangedNotification(
                AdvanceRequestId: advance.Id,
                Action: "Saldo validado",
                UserId: "plataforma",
                UserType: UserType.Plataforma,
                Note: $"Saldo pendente verificado: R$ {previousPending:N2} disponível para antecipação"),
                cancellationToken);

            balance.PendingBalance -= advance.GrossAmount;
            balance.AvailableBalance += advance.NetAmount;
            platformAccount.Balance += advance.FeeAmount;

            var creditTransaction = new BalanceTransaction
            {
                CreatorId = advance.CreatorId,
                Type = TransactionType.Advance,
                Amount = advance.GrossAmount,
                Description = $"Antecipação #{advance.Id} - Crédito valor bruto",
                ReferenceType = "AdvanceRequest",
                ReferenceId = advance.Id.ToString()
            };

            var feeTransaction = new BalanceTransaction
            {
                CreatorId = advance.CreatorId,
                Type = TransactionType.Fee,
                Amount = advance.FeeAmount,
                FeePercentage = advance.FeePercentage,
                Description = $"Taxa antecipação {advance.FeePercentage}% - Antecipação #{advance.Id}",
                ReferenceType = "AdvanceRequest",
                ReferenceId = advance.Id.ToString()
            };

            advance.ReleasedAt = DateTime.UtcNow;

            dbContext.BalanceTransactions.Add(creditTransaction);
            dbContext.BalanceTransactions.Add(feeTransaction);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation(
                "Antecipação {AdvanceId} processada. Pendente: R$ {PrevPending:N2} -> R$ {NewPending:N2}, Disponível: R$ {PrevAvailable:N2} -> R$ {NewAvailable:N2}",
                advance.Id, previousPending, balance.PendingBalance, previousAvailable, balance.AvailableBalance);

            await PublishHistoryAsync(advance, previousPending, balance.PendingBalance, previousAvailable, balance.AvailableBalance, cancellationToken);

            await mediator.Publish(new AdvanceStatusChangedNotification(
                AdvanceRequestId: advance.Id,
                Action: "Taxa de antecipação descontada",
                UserId: "plataforma",
                UserType: UserType.Plataforma,
                Note: $"Taxa de {advance.FeePercentage}%: R$ {advance.FeeAmount:N2}"),
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogWarning(ex, "Conflito de concorrência ao processar antecipação {AdvanceId}. Será retentado.", advance.Id);
            throw;
        }
    }

    private async Task PublishHistoryAsync(
        AdvanceRequest advance, decimal prevPending, decimal newPending, decimal prevAvailable, decimal newAvailable, CancellationToken cancellationToken)
    {
        await mediator.Publish(new AdvanceStatusChangedNotification(
            AdvanceRequestId: advance.Id,
            Action: "Saldo liberado",
            UserId: "plataforma",
            UserType: UserType.Plataforma,
            Note: $"Pendente: R$ {prevPending:N2} -> R$ {newPending:N2}, Disponível: R$ {prevAvailable:N2} -> R$ {newAvailable:N2}"),
            cancellationToken);
    }
}
