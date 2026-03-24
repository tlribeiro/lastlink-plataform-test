using LastLink.Receivables.Application.DTOs;

namespace LastLink.Receivables.Application.Services;

public interface IBalanceService
{
    Task<CreatorBalanceDto> GetByCreatorIdAsync(Guid creatorId, CancellationToken cancellationToken = default);
    Task<CreatorBalanceDto> CreateAsync(CreateCreatorBalanceRequest request, CancellationToken cancellationToken = default);
}
