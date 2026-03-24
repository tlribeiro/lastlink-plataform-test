using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Domain.Constants;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;

namespace LastLink.Receivables.Application.Services;

public class AdvanceCalculationService(
    ICreatorReferenceRepository creatorRepository) : IAdvanceCalculationService
{
    public async Task<AdvanceRequestDto> CalculateAsync(Guid creatorId, decimal amount, CancellationToken cancellationToken)
    {
        var creator = await creatorRepository.GetByIdAsync(creatorId, cancellationToken)
            ?? throw new DomainException($"Creator {creatorId} não encontrado.");

        var feePercentage = creator.AdvanceFeePercentage ?? DefaultFees.AdvancePercentage;
        var feeAmount = Math.Round(amount * feePercentage / 100m, 2);
        var netAmount = amount - feeAmount;

        return new AdvanceRequestDto(
            Id: Guid.Empty,
            CreatorId: creatorId,
            CreatorName: creator.Name,
            GrossAmount: amount,
            FeePercentage: feePercentage,
            FeeAmount: feeAmount,
            NetAmount: netAmount,
            Status: "Simulated",
            RejectionReason: null,
            CancellationReason: null,
            ReleasedAt: null,
            CreatedAt: DateTime.UtcNow);
    }
}
