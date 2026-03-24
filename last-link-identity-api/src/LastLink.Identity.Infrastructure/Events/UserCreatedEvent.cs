namespace LastLink.Identity.Infrastructure.Events;

public record UserCreatedEvent(
    Guid UserId,
    string Name,
    string Email,
    string Role,
    DateTime CreatedAt);
