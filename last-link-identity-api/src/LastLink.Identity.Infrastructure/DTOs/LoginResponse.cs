namespace LastLink.Identity.Infrastructure.DTOs;

public record LoginResponse(string Token, string Name, string Email, string Role, DateTime ExpiresAt);
