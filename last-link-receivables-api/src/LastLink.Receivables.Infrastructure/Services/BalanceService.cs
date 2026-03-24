using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Services;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;

namespace LastLink.Receivables.Infrastructure.Services;

public class BalanceService(
    ICreatorBalanceRepository balanceRepository,
    ICreatorReferenceRepository creatorRepository) : IBalanceService
{
    public async Task<CreatorBalanceDto> GetByCreatorIdAsync(Guid creatorId, CancellationToken cancellationToken = default)
    {
        var balance = await balanceRepository.GetByCreatorIdWithCreatorAsync(creatorId, cancellationToken)
            ?? throw new DomainException($"Saldo não encontrado para o creator {creatorId}.");

        return ToDto(balance);
    }

    public async Task<CreatorBalanceDto> CreateAsync(CreateCreatorBalanceRequest request, CancellationToken cancellationToken = default)
    {
        var creator = await creatorRepository.GetByIdAsync(request.CreatorId, cancellationToken);
        if (creator is null)
        {
            creator = new CreatorReference
            {
                Id = request.CreatorId,
                Name = request.CreatorName,
                AdvanceFeePercentage = request.AdvanceFeePercentage,
                SaleFeePercentage = request.SaleFeePercentage
            };
            await creatorRepository.AddAsync(creator, cancellationToken);
        }

        var existing = await balanceRepository.GetByCreatorIdTrackingAsync(request.CreatorId, cancellationToken);
        if (existing is not null)
        {
            existing.AvailableBalance = request.AvailableBalance;
            existing.PendingBalance = request.PendingBalance;
            existing.BlockedBalance = request.BlockedBalance;
            await balanceRepository.SaveChangesAsync(cancellationToken);

            var updated = await balanceRepository.GetByCreatorIdWithCreatorAsync(request.CreatorId, cancellationToken);
            return ToDto(updated!);
        }

        var balance = new CreatorBalance
        {
            CreatorId = request.CreatorId,
            AvailableBalance = request.AvailableBalance,
            PendingBalance = request.PendingBalance,
            BlockedBalance = request.BlockedBalance
        };

        await balanceRepository.AddAsync(balance, cancellationToken);
        await balanceRepository.SaveChangesAsync(cancellationToken);

        balance.Creator = creator;
        return ToDto(balance);
    }

    private static CreatorBalanceDto ToDto(CreatorBalance balance) => new(
        CreatorId: balance.CreatorId,
        CreatorName: balance.Creator.Name,
        AvailableBalance: balance.AvailableBalance,
        PendingBalance: balance.PendingBalance,
        BlockedBalance: balance.BlockedBalance,
        TotalBalance: balance.TotalBalance,
        Currency: balance.Currency,
        UpdatedAt: balance.UpdatedAt);
}
