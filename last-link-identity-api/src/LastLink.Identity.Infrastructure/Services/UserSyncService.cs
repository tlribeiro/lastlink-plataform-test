using LastLink.Identity.Infrastructure.Events;
using LastLink.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LastLink.Identity.Infrastructure.Services;

public class UserSyncService(
    IdentityDbContext dbContext,
    IEventPublisher eventPublisher,
    ILogger<UserSyncService> logger) : IUserSyncService
{
    public async Task<int> SyncAllAsync(CancellationToken cancellationToken = default)
    {
        var users = await dbContext.Users.ToListAsync(cancellationToken);
        var count = 0;

        foreach (var user in users)
        {
            try
            {
                var userEvent = new UserCreatedEvent(
                    user.Id, user.Name, user.Email, user.Role.ToString(), user.CreatedAt);

                await eventPublisher.PublishAsync("user-events", userEvent, "CreatorCreated", cancellationToken);
                count++;

                logger.LogInformation("Evento sincronizado para {UserId} ({Name}, {Role})", user.Id, user.Name, user.Role);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Falha ao sincronizar evento para {UserId}", user.Id);
            }
        }

        logger.LogInformation("Sincronização concluída: {Count}/{Total} usuários publicados", count, users.Count);
        return count;
    }
}
