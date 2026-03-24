using LastLink.Receivables.Application.DTOs;

namespace LastLink.Receivables.Application.Services;

public interface IAdvanceCalculationService
{
    Task<AdvanceRequestDto> CalculateAsync(Guid creatorId, decimal amount, CancellationToken cancellationToken);
}
