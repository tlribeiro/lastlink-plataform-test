namespace LastLink.Identity.Infrastructure.DTOs;

public record RegisterRequest(string Name, string Email, string Password, string Role);
