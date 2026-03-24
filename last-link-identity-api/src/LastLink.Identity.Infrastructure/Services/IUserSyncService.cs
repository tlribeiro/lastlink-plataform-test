namespace LastLink.Identity.Infrastructure.Services;

public interface IUserSyncService
{
    Task<int> SyncAllAsync(CancellationToken cancellationToken = default);
}
