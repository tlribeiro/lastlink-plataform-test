using LastLink.Receivables.Domain.Entities;

namespace LastLink.Receivables.Domain.Ports.Repositories;

public interface IPlatformAccountRepository : IRepository<PlatformAccount>
{
    Task<PlatformAccount> GetSingleAsync(CancellationToken cancellationToken = default);
}
