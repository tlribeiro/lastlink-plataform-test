using LastLink.Identity.Infrastructure.DTOs;

namespace LastLink.Identity.Infrastructure.Services;

public interface IUserSummaryService
{
    Task<UsersSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}
