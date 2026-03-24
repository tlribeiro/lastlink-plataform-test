using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LastLink.Receivables.Infrastructure.Persistence.Repositories;

public class PlatformAccountRepository(AppDbContext dbContext)
    : Repository<PlatformAccount>(dbContext), IPlatformAccountRepository
{
    public async Task<PlatformAccount> GetSingleAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet.FirstOrDefaultAsync(cancellationToken)
            ?? throw new DomainException("Conta da plataforma não encontrada.");
    }
}
