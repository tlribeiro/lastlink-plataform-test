using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Ports.Repositories;

namespace LastLink.Receivables.Infrastructure.Persistence.Repositories;

public class CreatorReferenceRepository(AppDbContext dbContext)
    : Repository<CreatorReference>(dbContext), ICreatorReferenceRepository
{
}
