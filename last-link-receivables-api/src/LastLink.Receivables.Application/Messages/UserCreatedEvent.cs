namespace LastLink.Receivables.Application.Messages;

public record UserCreatedEvent(
    Guid UserId,
    string Name,
    string Email,
    string Role,
    DateTime CreatedAt);
