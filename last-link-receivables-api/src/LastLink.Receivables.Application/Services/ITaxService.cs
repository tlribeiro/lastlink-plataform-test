using LastLink.Receivables.Application.DTOs;

namespace LastLink.Receivables.Application.Services;

public interface ITaxService
{
    Task<CreatorTaxDto> GetByCreatorIdAsync(Guid creatorId, CancellationToken cancellationToken = default);
    Task<CreatorTaxDto> UpdateAsync(Guid creatorId, UpdateCreatorTaxRequest request, CancellationToken cancellationToken = default);
}
