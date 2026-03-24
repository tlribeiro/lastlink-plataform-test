namespace LastLink.Identity.Infrastructure.DTOs;

public record UserDto(Guid Id, string Name, string Email, string Role, DateTime CreatedAt, DateTime? UpdatedAt = null);
