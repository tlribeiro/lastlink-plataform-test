using LastLink.Identity.Infrastructure.DTOs;

namespace LastLink.Identity.Infrastructure.Services;

public interface IUserQueryService
{
    Task<PagedResult<UserDto>> GetPagedAsync(
        string? role = null,
        string? name = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);

    Task<UserDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
