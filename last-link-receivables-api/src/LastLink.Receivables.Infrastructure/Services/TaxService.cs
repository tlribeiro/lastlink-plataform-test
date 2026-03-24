using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Services;
using LastLink.Receivables.Domain.Constants;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;

namespace LastLink.Receivables.Infrastructure.Services;

public class TaxService(ICreatorReferenceRepository creatorRepository) : ITaxService
{
    public async Task<CreatorTaxDto> GetByCreatorIdAsync(Guid creatorId, CancellationToken cancellationToken = default)
    {
        var creator = await creatorRepository.GetByIdAsync(creatorId, cancellationToken)
            ?? throw new DomainException($"Creator {creatorId} não encontrado.");

        return ToDto(creator);
    }

    public async Task<CreatorTaxDto> UpdateAsync(Guid creatorId, UpdateCreatorTaxRequest request, CancellationToken cancellationToken = default)
    {
        var creator = await creatorRepository.GetByIdAsync(creatorId, cancellationToken)
            ?? throw new DomainException($"Creator {creatorId} não encontrado.");

        creator.AdvanceFeePercentage = request.AdvanceFeePercentage;
        creator.SaleFeePercentage = request.SaleFeePercentage;

        creatorRepository.Update(creator);
        await creatorRepository.SaveChangesAsync(cancellationToken);

        return ToDto(creator);
    }

    private static CreatorTaxDto ToDto(Domain.Entities.CreatorReference creator) => new(
        CreatorId: creator.Id,
        CreatorName: creator.Name,
        AdvanceFeePercentage: creator.AdvanceFeePercentage ?? DefaultFees.AdvancePercentage,
        SaleFeePercentage: creator.SaleFeePercentage ?? DefaultFees.SalePercentage);
}
